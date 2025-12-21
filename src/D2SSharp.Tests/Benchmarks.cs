using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using D2SSharp.Data;
using D2SSharp.Model;

namespace D2SSharp.Tests;

/// <summary>
/// Benchmarks for D2Save serialization and deserialization.
/// Run with: dotnet run -c Release -- --filter "*"
/// </summary>
[MemoryDiagnoser]
public class D2SaveBenchmarks
{
    private byte[] _rokaBytes = null!;
    private D2Save _rokaSave = null!;
    private byte[] _writeBuffer = null!;

    [GlobalSetup]
    public void Setup()
    {
        // Load Roka.d2s from Resources/99/
        string path = Path.Combine("Resources", "99", "Roka.d2s");
        _rokaBytes = File.ReadAllBytes(path);

        // Pre-parse for write benchmark
        _rokaSave = D2Save.Read(_rokaBytes);

        // Pre-allocate buffer for write benchmark
        _writeBuffer = new byte[_rokaSave.EstimateSize()];
    }

    [Benchmark]
    public D2Save Deserialize()
    {
        return D2Save.Read(_rokaBytes);
    }

    [Benchmark]
    public int Serialize()
    {
        return _rokaSave.Write(_writeBuffer);
    }

    [Benchmark]
    public int RoundTrip()
    {
        var save = D2Save.Read(_rokaBytes);
        return save.Write(_writeBuffer);
    }

    [Benchmark]
    public string Overlay_ReadName()
    {
        ref var overlay = ref D2SaveLayout.From(_rokaBytes);
        return overlay.Name;
    }

    [Benchmark]
    public void Overlay_ModifyAndChecksum()
    {
        // Make a copy so we don't corrupt the original
        var copy = _rokaBytes.ToArray();
        ref var overlay = ref D2SaveLayout.From(copy);
        overlay.Name = "TestName";
        overlay.Character.Level = 99;
        D2SaveLayout.UpdateChecksum(copy);
    }
}

/// <summary>
/// Entry point for running benchmarks.
/// To run: dotnet run -c Release --project src/D2SSharp.Tests -- --filter "*"
/// </summary>
public static class BenchmarkRunner
{
    public static void Main(string[] args)
    {
        BenchmarkDotNet.Running.BenchmarkRunner.Run<D2SaveBenchmarks>(args: args);
    }
}
