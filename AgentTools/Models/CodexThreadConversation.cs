using System.Collections.Generic;

namespace AgentTools.Models;

public sealed class CodexThreadConversation
{
    public CodexThreadSummary Thread { get; set; } = new CodexThreadSummary();

    public IReadOnlyList<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
