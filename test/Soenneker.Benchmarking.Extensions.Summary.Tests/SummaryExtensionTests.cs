using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Benchmarking.Extensions.Summary.Tests;

public class SummaryExtensionTests
{
    [Test]
    public async Task Writes_multichunk_log_without_extra_line_breaks(CancellationToken cancellationToken)
    {
        string text = new string('a', 8191) + "🌟\r\n" + new string('b', 18000);
        using var reader = new StringReader(text);
        using var writer = new StringWriter();
        await SummaryExtension.WriteLog(reader, writer, cancellationToken);
        await Assert.That(writer.ToString()).IsEqualTo(text + Environment.NewLine);
    }

    [Test]
    public async Task Prints_empty_log_message(CancellationToken cancellationToken)
    {
        using var writer = new StringWriter();
        await SummaryExtension.WriteLog(TextReader.Null, writer, cancellationToken);
        await Assert.That(writer.ToString()).IsEqualTo("(BenchmarkDotNet log file was empty.)" + Environment.NewLine);
    }
}
