using System.Buffers;
using System.Runtime.CompilerServices;
using Soenneker.Utils.MemoryStream;
using Microsoft.Extensions.Logging.Abstractions;
using Soenneker.Utils.File.Abstract;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

[assembly: InternalsVisibleTo("Soenneker.Benchmarking.Extensions.Summary.Tests")]

namespace Soenneker.Benchmarking.Extensions.Summary;

/// <summary>
/// Providing helper methods for BenchmarkDotNet's Summary object.
/// </summary>
public static class SummaryExtension
{
    private static readonly IFileUtil _fileUtil = new Soenneker.Utils.File.FileUtil(NullLogger<Soenneker.Utils.File.FileUtil>.Instance, new MemoryStreamUtil());

    /// <summary>
    /// Writes the benchmark summary and key statistics to the log.
    /// </summary>
    /// <param name="summary">Benchmark summary to write to the log.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the output summary to log operation is complete.</returns>
    public static async ValueTask OutputSummaryToLog(this BenchmarkDotNet.Reports.Summary summary, CancellationToken cancellationToken = default)
    {
        if (summary is null)
            throw new ArgumentNullException(nameof(summary));

        TestContext? context = TestContext.Current;

        if (context is null)
            return;

        string? path = summary.LogFilePath;

        if (string.IsNullOrWhiteSpace(path) || !await _fileUtil.Exists(path, cancellationToken))
        {
            context.Output.WriteLine("BenchmarkDotNet log file path was null/empty or the file does not exist.");

            if (!string.IsNullOrWhiteSpace(path))
                context.Output.WriteLine($"LogFilePath: {path}");

            return;
        }

        cancellationToken.ThrowIfCancellationRequested();

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 64 * 1024,
            options: FileOptions.Asynchronous | FileOptions.SequentialScan);

        using var reader = new StreamReader(stream);

        await WriteLog(reader, context.Output.StandardOutput, cancellationToken).ConfigureAwait(false);
    }

    internal static async ValueTask WriteLog(TextReader reader, TextWriter output, CancellationToken cancellationToken)
    {
        char[] buffer = ArrayPool<char>.Shared.Rent(8192);
        try
        {
            bool empty = true;
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false)) != 0)
            {
                output.Write(buffer, 0, read);
                empty = false;
            }

            if (empty)
                output.WriteLine("(BenchmarkDotNet log file was empty.)");
            else
                output.WriteLine();
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer, clearArray: true);
        }
    }
}
