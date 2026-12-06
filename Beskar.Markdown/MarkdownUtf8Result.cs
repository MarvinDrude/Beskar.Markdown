using Beskar.Markdown.Parsing.Models;

namespace Beskar.Markdown;

public record MarkdownUtf8Result<TData>(byte[] Html, MarkdownContext<TData> Context);
