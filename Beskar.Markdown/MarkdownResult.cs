using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown;

public record MarkdownResult<TData>(string Html, MarkdownContext<TData> Context);

public readonly record struct MarkdownRenderedOutput(string Html, string PlainText);

public record MarkdownFullResult<TData>(string Html, string PlainText, MarkdownContext<TData> Context);
