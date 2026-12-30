using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class DeterminismTest : MonoBehaviour
{
    [SerializeField] uint gameSeed = 12345;

    const int Buckets = 10;
    const int UniformityDraws = 1_000_000;
    const int SpeedCalls = 10_000_000;
    const int Systems = 1000;
    const int Planets = 8;

    // "Combine" : fabrique la graine d'un enfant a partir de celle du parent et de son numéro
    static uint Naive(uint parent, int index) => parent * 31u + (uint)index;
    static uint WangCombine(uint parent, int index) => Wang((uint)index + Wang(parent));
    static uint PcgCombine(uint parent, int index) => Pcg((uint)index + Pcg(parent));

    static uint Wang(uint v)
    {
        v = (v ^ 61u) ^ (v >> 16);
        v *= 9u;
        v ^= v >> 4;
        v *= 0x27d4eb2du;
        v ^= v >> 15;
        return v;
    }

    static uint Pcg(uint v)
    {
        uint state = v * 747796405u + 2891336453u;
        uint word = ((state >> (int)((state >> 28) + 4u)) ^ state) * 277803737u;
        return (word >> 22) ^ word;
    }

    void Start()
    {
        string folder = Path.Combine(Application.dataPath, "..", "Results");
        Directory.CreateDirectory(folder);
        var fr = new CultureInfo("fr-FR");

        var names = new[] { "Naif", "Wang", "PCG" };
        var functions = new Func<uint, int, uint>[] { Naive, WangCombine, PcgCombine };

        var csv = new StringBuilder("Méthode;Ecart max (%);Temps (ns/appel);Reproductible;Empreinte\n");

        for (int i = 0; i < functions.Length; i++)
        {
            SaveImage(functions[i], Path.Combine(folder, $"image_{names[i]}.png"));
            double deviation = Uniformity(functions[i]);
            double speed = Speed(functions[i]);
            bool same = Reproducible(functions[i], out uint fingerprint);
            uint initialSeed = gameSeed;
            double sum = 0;
            for (uint s = 1; s <= 100; s++)
            {
                gameSeed = s;
                sum += Uniformity(functions[i]);
            }
            gameSeed = initialSeed;
            Debug.Log($"{names[i]} : écart max moyen sur 100 graines = {sum / 100:F3} %");

            csv.AppendLine(string.Join(";", names[i],
                deviation.ToString("F2", fr), speed.ToString("F2", fr),
                same ? "oui" : "non", fingerprint.ToString()));
        }

        File.WriteAllText(Path.Combine(folder, "results.csv"), csv.ToString());
        Debug.Log(csv.ToString());
        Debug.Log("Résultats écrits dans : " + Path.GetFullPath(folder));
    }

    // Test 1 : image 256x256
    void SaveImage(Func<uint, int, uint> combine, string path)
    {
        var tex = new Texture2D(256, 256);
        for (int x = 0; x < 256; x++)
            for (int y = 0; y < 256; y++)
            {
                byte g = (byte)(combine(combine(gameSeed, x), y) & 255u);
                tex.SetPixel(x, y, new Color32(g, g, g, 255));
            }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Destroy(tex);
    }

    // Test 2 : repartition dans 10 cases, écart maximal par rapport a l'idéal
    double Uniformity(Func<uint, int, uint> combine)
    {
        var counts = new int[Buckets];
        for (int i = 0; i < UniformityDraws; i++)
        {
            double value01 = (combine(gameSeed, i) >> 8) / 16777216.0;
            counts[(int)(value01 * Buckets)]++;
        }

        double expected = UniformityDraws / (double)Buckets;
        double worst = 0;
        foreach (int c in counts)
            worst = Math.Max(worst, Math.Abs(c - expected) / expected * 100.0);
        return worst;
    }

    // Test 3 : temps moyen d'un appel
    double Speed(Func<uint, int, uint> combine)
    {
        uint sink = 0;
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < SpeedCalls; i++)
            sink ^= combine(gameSeed, i);
        watch.Stop();

        if (sink == 1) Debug.Log(""); // empeche de supprimer le calcul
        return watch.Elapsed.TotalMilliseconds * 1_000_000.0 / SpeedCalls;
    }

    // Test 4 : même resultat quel que soit l'ordre de generation ?
    bool Reproducible(Func<uint, int, uint> combine, out uint fingerprint)
    {
        var forward = new uint[Systems * Planets];
        var backward = new uint[Systems * Planets];

        for (int i = 0; i < forward.Length; i++)
            forward[i] = combine(combine(gameSeed, i / Planets), i % Planets);

        for (int i = backward.Length - 1; i >= 0; i--)
            backward[i] = combine(combine(gameSeed, i / Planets), i % Planets);

        bool same = true;
        fingerprint = 0;
        for (int i = 0; i < forward.Length; i++)
        {
            if (forward[i] != backward[i]) same = false;
            fingerprint = Pcg(fingerprint ^ forward[i]); // résumé de tout l'univers généré
        }
        return same;
    }
}