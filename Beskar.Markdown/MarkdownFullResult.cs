using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown;

public record MarkdownFullResult<TData>(string Html, string PlainText, MarkdownContext<TData> Context);
