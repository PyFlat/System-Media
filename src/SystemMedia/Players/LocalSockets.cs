using System.IO.Pipes;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace SystemMedia.Players;

// Named pipes on Windows, Unix sockets elsewhere. A name with * or ? is matched against the last path
// segment, because players such as SMPlayer put their process id into it.
internal static partial class LocalSockets
{
	private const string PipePrefix = @"\\.\pipe\";
	private const int FindExInfoBasic = 1;
	private const int FindExSearchNameMatch = 0;
	private const int FindFirstExLargeFetch = 2;
	private static readonly IntPtr _invalidHandle = new(-1);
	private static readonly TimeSpan _connectTimeout = TimeSpan.FromSeconds(1);

	internal static IReadOnlyList<string> Find(IReadOnlyList<string> names)
	{
		var found = new List<string>();
		IReadOnlyList<string>? socketFiles = null;
		foreach (var name in names)
		{
			if (!IsForThisSystem(name))
			{
				continue;
			}

			if (!IsPattern(name))
			{
				var endpoint = Normalize(name);
				if (OperatingSystem.IsWindows()
					? PipesEndingWith(LastSegment(endpoint)).Contains(endpoint, StringComparer.OrdinalIgnoreCase)
					: File.Exists(endpoint))
				{
					found.Add(endpoint);
				}

				continue;
			}

			var candidates = OperatingSystem.IsWindows() ? PipesEndingWith(LastSegment(name)) : socketFiles ??= ListSocketFiles();
			var pattern = PatternToRegex(name);
			found.AddRange(candidates.Where(candidate => pattern.IsMatch(LastSegment(candidate))));
		}

		return [.. found.Distinct(StringComparer.Ordinal)];
	}

	internal static async Task<Stream> ConnectAsync(string endpoint, CancellationToken cancellationToken)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		timeout.CancelAfter(_connectTimeout);
		if (OperatingSystem.IsWindows())
		{
			var pipe = new NamedPipeClientStream(".", endpoint, PipeDirection.InOut, PipeOptions.Asynchronous);
			try
			{
				await pipe.ConnectAsync(timeout.Token);
				return pipe;
			}
			catch
			{
				await pipe.DisposeAsync();
				throw;
			}
		}

		var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
		try
		{
			await socket.ConnectAsync(new UnixDomainSocketEndPoint(endpoint), timeout.Token);
			return new NetworkStream(socket, ownsSocket: true);
		}
		catch
		{
			socket.Dispose();
			throw;
		}
	}

	internal static bool IsPattern(string name) => name.AsSpan().IndexOfAny('*', '?') >= 0;

	internal static Regex PatternToRegex(string pattern) =>
		new("^" + Regex.Escape(LastSegment(pattern)).Replace(@"\*", ".*", StringComparison.Ordinal).Replace(@"\?", ".", StringComparison.Ordinal) + "$",
			RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	internal static string LastSegment(string name)
	{
		var separator = name.LastIndexOfAny(['\\', '/']);
		return separator >= 0 ? name[(separator + 1)..] : name;
	}

	private static bool IsForThisSystem(string name) =>
		OperatingSystem.IsWindows() ? !name.StartsWith('/') : !name.StartsWith(PipePrefix, StringComparison.OrdinalIgnoreCase);

	private static string Normalize(string name)
	{
		if (OperatingSystem.IsWindows())
		{
			return name.StartsWith(PipePrefix, StringComparison.OrdinalIgnoreCase) ? name[PipePrefix.Length..] : name;
		}

		return Path.IsPathRooted(name) ? name : Path.Combine(Path.GetTempPath(), name);
	}

	// Without the \\.\pipe\ prefix. Directory.EnumerateFiles reads every pipe, seconds with tens of thousands.
	private static unsafe List<string> PipesEndingWith(string lastSegment)
	{
		var pipes = new List<string>();
		var handle = FindFirstFileExW(PipePrefix + "*" + lastSegment, FindExInfoBasic, out var data, FindExSearchNameMatch, IntPtr.Zero, FindFirstExLargeFetch);
		if (handle == _invalidHandle)
		{
			return pipes;
		}

		try
		{
			do
			{
				pipes.Add(new string(data.FileName));
			}
			while (FindNextFileW(handle, out data));
		}
		finally
		{
			FindClose(handle);
		}

		return pipes;
	}

	private static List<string> ListSocketFiles()
	{
		try
		{
			return [.. new[] { Path.GetTempPath(), "/tmp" }
				.Where(Directory.Exists)
				.Distinct(StringComparer.Ordinal)
				.SelectMany(directory => Directory.EnumerateFileSystemEntries(directory))];
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return [];
		}
	}

	[LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
	private static partial IntPtr FindFirstFileExW(string fileName, int infoLevel, out FindData data, int searchOp, IntPtr searchFilter, int additionalFlags);

	[LibraryImport("kernel32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool FindNextFileW(IntPtr handle, out FindData data);

	[LibraryImport("kernel32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool FindClose(IntPtr handle);

	// WIN32_FIND_DATAW; 11 DWORDs of attributes, times and sizes precede the name.
	[StructLayout(LayoutKind.Sequential)]
	private unsafe struct FindData
	{
		public fixed uint Header[11];
		public fixed char FileName[260];
		public fixed char AlternateFileName[14];
	}
}
