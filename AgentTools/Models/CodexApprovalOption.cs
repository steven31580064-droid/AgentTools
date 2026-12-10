using Newtonsoft.Json.Linq;

namespace AgentTools.Models;

public sealed class CodexApprovalOption
{
    public CodexApprovalOption(string key, JToken decision)
    {
        Key = key;
        Decision = decision;
    }

    public string Key { get; }

    public JToken Decision { get; }
}
