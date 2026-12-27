using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace Unico.Agent;

/// <summary>
/// The most basic agent loop there is, against any OpenAI-compatible <c>/chat/completions</c> endpoint
/// (OpenAI, DeepSeek, a LiteLLM or Ollama gateway, ...). Two read-only tools, confined to the working directory.
/// Configure with UNICO_BASE_URL, UNICO_API_KEY and UNICO_MODEL (OPENAI_BASE_URL, OPENAI_API_KEY and OPENAI_MODEL also work).
/// </summary>
// ponytail: no streaming, no retries, no context trimming. Add streaming first when replies feel slow.
public sealed class Llm
{
	private const string System = "You are Unico Agent, a coding assistant running in a terminal. You can look at the project in the "
		+ "current directory with the list_files and read_file tools. Answer in short plain text: no markdown, no tables.";
	private static readonly string Tools = """
		[{"type":"function","function":{"name":"list_files","description":"List the files and folders in a directory of the project.",
		  "parameters":{"type":"object","properties":{"path":{"type":"string","description":"Directory, relative to the project root. Use . for the root."}},"required":["path"]}}},
		 {"type":"function","function":{"name":"read_file","description":"Read a text file of the project.",
		  "parameters":{"type":"object","properties":{"path":{"type":"string","description":"File, relative to the project root."}},"required":["path"]}}}]
		""";

	private readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(3) };
	private readonly string _url;
	private readonly string _root = Path.GetFullPath(Directory.GetCurrentDirectory());
	private JsonArray _messages = [];
	public string Model { get; }
	public int Tokens { get; private set; }

	private Llm(string baseUrl, string? key, string model)
	{
		_url = baseUrl.TrimEnd('/') + "/chat/completions"; Model = model;
		if (key is not null) _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
		Reset();
	}

	/// <summary>Null when nothing is configured: the app then plays its scripted demo.</summary>
	public static Llm? FromEnvironment()
	{
		static string? Env(params string[] names) => names.Select(Environment.GetEnvironmentVariable).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
		string? key = Env("UNICO_API_KEY", "OPENAI_API_KEY"), url = Env("UNICO_BASE_URL", "OPENAI_BASE_URL");
		return key is null && url is null ? null : new Llm(url ?? "https://api.openai.com/v1", key, Env("UNICO_MODEL", "OPENAI_MODEL") ?? "gpt-4o-mini");
	}

	public void Reset() { _messages = [new JsonObject { ["role"] = "system", ["content"] = System }]; Tokens = 0; }
	public void AddUser(string text) => _messages.Add(new JsonObject { ["role"] = "user", ["content"] = text });

	/// <summary>One round trip. The reply joins the history; it either has content or asks for tools.</summary>
	public async Task<JsonNode> Complete(CancellationToken cancel)
	{
		var body = new JsonObject { ["model"] = Model, ["messages"] = _messages.DeepClone(), ["tools"] = JsonNode.Parse(Tools) };
		using var response = await _http.PostAsync(_url, new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"), cancel);
		var text = await response.Content.ReadAsStringAsync(cancel);
		if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"{(int)response.StatusCode} from the model endpoint: {text[..Math.Min(text.Length, 200)]}");
		var json = JsonNode.Parse(text)!;
		Tokens = json["usage"]?["total_tokens"]?.GetValue<int>() ?? Tokens;
		var message = json["choices"]![0]!["message"]!.DeepClone();
		_messages.Add(message);
		return message;
	}

	/// <summary>Runs one tool call and records its result for the next round. Returns a one-line summary for the screen.</summary>
	public (string Summary, bool Ok) Run(JsonNode call)
	{
		var (result, summary, ok) = Execute(call["function"]?["name"]?.GetValue<string>(), Argument(call));
		_messages.Add(new JsonObject { ["role"] = "tool", ["tool_call_id"] = call["id"]?.GetValue<string>(), ["content"] = result });
		return (summary, ok);
	}

	public static string Argument(JsonNode call)
	{
		try { return JsonNode.Parse(call["function"]?["arguments"]?.GetValue<string>() ?? "{}")?["path"]?.GetValue<string>() ?? "."; }
		catch (Exception) { return "."; }
	}

	private (string Result, string Summary, bool Ok) Execute(string? tool, string path)
	{
		try
		{
			// The model chooses the path, so it is untrusted: nothing outside the project root.
			var full = Path.GetFullPath(Path.Combine(_root, path));
			if (full != _root && !full.StartsWith(_root + Path.DirectorySeparatorChar)) return ("Refused: outside the project.", "Refused: outside the project", false);
			switch (tool)
			{
				case "list_files":
					var entries = Directory.EnumerateFileSystemEntries(full).Select(e => Path.GetFileName(e) + (Directory.Exists(e) ? "/" : "")).Order().Take(200).ToArray();
					return (string.Join("\n", entries), $"{entries.Length} entries", true);
				case "read_file":
					var text = File.ReadAllText(full);
					return (text.Length > 8000 ? text[..8000] + "\n[truncated]" : text, $"Read {text.Count(c => c == '\n') + 1} lines", true);
				default: return ($"Unknown tool {tool}.", "Unknown tool", false);
			}
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return (e.Message, e.Message, false); }
	}

	/// <summary>The one check that matters here: the tools cannot leave the project.</summary>
	public static void SelfCheck()
	{
		var llm = new Llm("http://localhost", null, "none");
		foreach (var path in new[] { "..", "../x", "/etc/hosts", "a/../../x" })
			if (llm.Execute("read_file", path).Ok || llm.Execute("list_files", path).Ok) throw new InvalidOperationException($"escaped the project root with {path}");
		if (!llm.Execute("list_files", ".").Ok) throw new InvalidOperationException("cannot list the project root");
		Console.WriteLine("ok");
	}
}
