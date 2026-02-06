using AudioTranscriber;

if (args.Length < 1)
{
    Console.WriteLine("Uso: AudioTranscriber <cartella_audio> [percorso_modello_whisper]");
    Console.WriteLine();
    Console.WriteLine("  <cartella_audio>            Cartella contenente i file audio da trascrivere");
    Console.WriteLine("  [percorso_modello_whisper]   Percorso al file modello Whisper .bin (default: ggml-base.bin)");
    Console.WriteLine();
    Console.WriteLine("Formati supportati: .wav, .mp3, .flac, .ogg, .m4a, .wma, .aac");
    Console.WriteLine();
    Console.WriteLine("I file trascritti verranno spostati nella sottocartella 'completati'.");
    return 1;
}

string cartellaAudio = args[0];
string percorsoModello = args.Length >= 2 ? args[1] : "ggml-base.bin";

var transcriber = new AudioTranscriberService(cartellaAudio, percorsoModello);
return await transcriber.ElaboraAsync();
