using Whisper.net;

namespace AudioTranscriber;

/// <summary>
/// Servizio principale che orchestra la trascrizione dei file audio
/// e la loro organizzazione nelle cartelle.
/// </summary>
public class AudioTranscriberService
{
    private const string CartellaCompletati = "completati";

    private readonly string _cartellaInput;
    private readonly string _percorsoModello;

    public AudioTranscriberService(string cartellaInput, string percorsoModello)
    {
        _cartellaInput = Path.GetFullPath(cartellaInput);
        _percorsoModello = Path.GetFullPath(percorsoModello);
    }

    public async Task<int> ElaboraAsync()
    {
        // Verifica che la cartella di input esista
        if (!Directory.Exists(_cartellaInput))
        {
            Console.Error.WriteLine($"Errore: la cartella '{_cartellaInput}' non esiste.");
            return 1;
        }

        // Verifica che il modello esista
        if (!File.Exists(_percorsoModello))
        {
            Console.Error.WriteLine($"Errore: il modello Whisper '{_percorsoModello}' non trovato.");
            Console.Error.WriteLine();
            Console.Error.WriteLine("Scarica un modello da: https://huggingface.co/ggerganov/whisper.cpp/tree/main");
            Console.Error.WriteLine("Esempio: ggml-base.bin (dimensione ~148 MB)");
            Console.Error.WriteLine("         ggml-small.bin (dimensione ~488 MB, piu' preciso)");
            return 1;
        }

        // Cerca tutti i file audio supportati
        var fileAudio = TrovaFileAudio();

        if (fileAudio.Count == 0)
        {
            Console.WriteLine("Nessun file audio trovato nella cartella specificata.");
            Console.WriteLine($"Formati supportati: {string.Join(", ", AudioConverter.GetEstensioniSupportate())}");
            return 0;
        }

        Console.WriteLine($"Trovati {fileAudio.Count} file audio da trascrivere.");
        Console.WriteLine();

        // Crea la cartella 'completati' se non esiste
        string cartellaDestinazione = Path.Combine(_cartellaInput, CartellaCompletati);
        Directory.CreateDirectory(cartellaDestinazione);

        // Inizializza Whisper
        using var whisperFactory = WhisperFactory.FromPath(_percorsoModello);

        int completati = 0;
        int errori = 0;

        foreach (var file in fileAudio)
        {
            string nomeFile = Path.GetFileName(file);
            Console.WriteLine($"[{completati + errori + 1}/{fileAudio.Count}] Trascrizione: {nomeFile}");

            try
            {
                // Trascrivi il file audio
                string trascrizione = await TrascriviFileAsync(whisperFactory, file);

                // Salva la trascrizione su file di testo
                SalvaTrascrizione(file, trascrizione);

                // Sposta il file audio nella cartella 'completati'
                SpostaFileCompletato(file, cartellaDestinazione);

                completati++;
                Console.WriteLine($"  -> Completato.");
            }
            catch (Exception ex)
            {
                errori++;
                Console.Error.WriteLine($"  -> Errore: {ex.Message}");
            }

            Console.WriteLine();
        }

        Console.WriteLine("=== Riepilogo ===");
        Console.WriteLine($"  Trascritti con successo: {completati}");
        Console.WriteLine($"  Errori: {errori}");
        Console.WriteLine($"  File completati spostati in: {cartellaDestinazione}");

        return errori > 0 ? 1 : 0;
    }

    private List<string> TrovaFileAudio()
    {
        return Directory.EnumerateFiles(_cartellaInput, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => AudioConverter.IsFormatoSupportato(Path.GetExtension(f)))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<string> TrascriviFileAsync(WhisperFactory factory, string percorsoFile)
    {
        Console.WriteLine("  -> Conversione audio in formato PCM 16kHz...");
        var samples = AudioConverter.ConvertToWhisperFormat(percorsoFile);

        Console.WriteLine("  -> Trascrizione in corso...");

        using var processor = factory.CreateBuilder()
            .WithLanguage("auto")
            .Build();

        var segmenti = new List<string>();

        await foreach (var segmento in processor.ProcessAsync(samples))
        {
            string testo = segmento.Text.Trim();
            if (!string.IsNullOrEmpty(testo))
            {
                segmenti.Add(testo);
            }
        }

        return string.Join(Environment.NewLine, segmenti);
    }

    private void SalvaTrascrizione(string percorsoFileAudio, string trascrizione)
    {
        string nomeBase = Path.GetFileNameWithoutExtension(percorsoFileAudio);
        string cartella = Path.GetDirectoryName(percorsoFileAudio)!;
        string percorsoTesto = Path.Combine(cartella, $"{nomeBase}.txt");

        // Se esiste gia' un file con lo stesso nome, aggiungi un suffisso
        int contatore = 1;
        while (File.Exists(percorsoTesto))
        {
            percorsoTesto = Path.Combine(cartella, $"{nomeBase}_{contatore}.txt");
            contatore++;
        }

        File.WriteAllText(percorsoTesto, trascrizione, System.Text.Encoding.UTF8);
        Console.WriteLine($"  -> Trascrizione salvata: {Path.GetFileName(percorsoTesto)}");
    }

    private void SpostaFileCompletato(string percorsoFile, string cartellaDestinazione)
    {
        string nomeFile = Path.GetFileName(percorsoFile);
        string destinazione = Path.Combine(cartellaDestinazione, nomeFile);

        // Se esiste gia' un file con lo stesso nome nella cartella completati
        int contatore = 1;
        string nomeBase = Path.GetFileNameWithoutExtension(percorsoFile);
        string estensione = Path.GetExtension(percorsoFile);

        while (File.Exists(destinazione))
        {
            destinazione = Path.Combine(cartellaDestinazione, $"{nomeBase}_{contatore}{estensione}");
            contatore++;
        }

        File.Move(percorsoFile, destinazione);
        Console.WriteLine($"  -> File spostato in: completati/{Path.GetFileName(destinazione)}");
    }
}
