using NAudio.Wave;

namespace AudioTranscriber;

/// <summary>
/// Converte file audio di vari formati in WAV PCM 16kHz mono,
/// il formato richiesto da Whisper.
/// </summary>
public static class AudioConverter
{
    private static readonly HashSet<string> EstensioniSupportate = new(StringComparer.OrdinalIgnoreCase)
    {
        ".wav", ".mp3", ".flac", ".ogg", ".m4a", ".wma", ".aac"
    };

    public static bool IsFormatoSupportato(string estensione)
        => EstensioniSupportate.Contains(estensione);

    public static IEnumerable<string> GetEstensioniSupportate() => EstensioniSupportate;

    /// <summary>
    /// Converte un file audio in un array di float normalizzati (PCM 16kHz mono)
    /// pronto per Whisper.
    /// </summary>
    public static float[] ConvertToWhisperFormat(string percorsoFile)
    {
        using var reader = new AudioFileReader(percorsoFile);

        // Resample a 16kHz mono se necessario
        var formatoTarget = new WaveFormat(16000, 16, 1);
        using var resampler = new MediaFoundationResampler(reader, formatoTarget);
        resampler.ResamplerQuality = 60;

        using var memoryStream = new MemoryStream();
        var buffer = new byte[4096];
        int bytesRead;

        while ((bytesRead = resampler.Read(buffer, 0, buffer.Length)) > 0)
        {
            memoryStream.Write(buffer, 0, bytesRead);
        }

        var pcmBytes = memoryStream.ToArray();

        // Converte i byte PCM 16-bit in float normalizzati [-1.0, 1.0]
        var samples = new float[pcmBytes.Length / 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short sample = BitConverter.ToInt16(pcmBytes, i * 2);
            samples[i] = sample / 32768f;
        }

        return samples;
    }
}
