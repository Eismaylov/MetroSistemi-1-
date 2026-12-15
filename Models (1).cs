using System.Drawing;
using System.Text.Json;

namespace MetroSistemi;

public class Station
{
    public string Name;
    public int X, Y;
    public HashSet<string> Lines = new();
    public override string ToString() => Name;
}

public class Edge
{
    public Station A, B;
    public string Line;
    public bool Transfer;
}

public class RouteResult
{
    public List<Station> Path = new();
    public int Stops;
    public int Transfers;
    public int Minutes;
}

public class Sale
{
    public DateTime Date { get; set; }
    public string From { get; set; }
    public string To { get; set; }
    public string Type { get; set; }
    public int Qty { get; set; }
    public decimal Total { get; set; }
    public string Payment { get; set; }
}

public class Card
{
    public string Id { get; set; }
    public string Owner { get; set; }
    public decimal Balance { get; set; }
}

public class AppData
{
    public List<Sale> Sales { get; set; } = new();
    public List<Card> Cards { get; set; } = new();

    static string FilePath
    {
        get
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MetroSistemi");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "data.json");
        }
    }

    public static AppData Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppData>(File.ReadAllText(FilePath)) ?? new AppData();
        }
        catch { }
        return new AppData();
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); }
        catch (Exception ex) { MessageBox.Show("Yadda saxlama xətası: " + ex.Message); }
    }
}

public class MetroNetwork
{
    public Dictionary<string, Station> Stations = new();
    public Dictionary<string, List<Station>> Lines = new();
    public Dictionary<string, Color> Colors = new();
    public List<Edge> Edges = new();
    readonly Dictionary<Station, List<Edge>> adj = new();

    public MetroNetwork()
    {
        // Koordinatlar xəritə üçündür (1150 x 480). İstədiyiniz kimi dəyişə bilərsiniz.
        AddLine("Qırmızı xətt", Color.FromArgb(220, 40, 50),
            ("Həzi Aslanov", 50, 90), ("Əhmədli", 105, 115), ("Xalqlar Dostluğu", 160, 140),
            ("Neftçilər", 215, 165), ("Qara Qarayev", 270, 190), ("Koroğlu", 325, 215),
            ("Ulduz", 380, 240), ("Nərimanov", 435, 265), ("Gənclik", 490, 290),
            ("28 May", 545, 315), ("Sahil", 600, 340), ("İçərişəhər", 655, 365),
            ("Nizami Gəncəvi", 710, 390), ("Elmlər Akademiyası", 775, 350), ("İnşaatçılar", 835, 310),
            ("20 Yanvar", 895, 270), ("Memar Əcəmi", 955, 230), ("Nəsimi", 1010, 190),
            ("Azadlıq Prospekti", 1060, 150), ("Dərnəgül", 1110, 110));

        AddLine("Yaşıl xətt", Color.FromArgb(30, 160, 80),
            ("28 May", 545, 315), ("Cəfər Cabbarlı", 610, 270), ("Xətai", 670, 225),
            ("8 Noyabr", 730, 180), ("Memar Əcəmi-2", 790, 135), ("Avtovağzal", 850, 90));

        AddTransfer("Memar Əcəmi", "Memar Əcəmi-2");
    }

    public void AddLine(string line, Color color, params (string name, int x, int y)[] st)
    {
        Colors[line] = color;
        var list = new List<Station>();
        Lines[line] = list;
        Station prev = null;
        foreach (var s in st)
        {
            if (!Stations.TryGetValue(s.name, out var S))
            {
                S = new Station { Name = s.name, X = s.x, Y = s.y };
                Stations[s.name] = S;
            }
            S.Lines.Add(line);
            list.Add(S);
            if (prev != null) AddEdge(prev, S, line, false);
            prev = S;
        }
    }

    public void AddTransfer(string a, string b) => AddEdge(Stations[a], Stations[b], "", true);

    void AddEdge(Station a, Station b, string line, bool transfer)
    {
        var e = new Edge { A = a, B = b, Line = line, Transfer = transfer };
        Edges.Add(e);
        if (!adj.ContainsKey(a)) adj[a] = new();
        if (!adj.ContainsKey(b)) adj[b] = new();
        adj[a].Add(e);
        adj[b].Add(e);
    }

    public bool IsTransfer(Station s) => s.Lines.Count > 1 || Edges.Any(e => e.Transfer && (e.A == s || e.B == s));

    // Dijkstra: hər stansiya arası 2 dəq, xətt dəyişmə 3 dəq, keçid dəhlizi 5 dəq
    public RouteResult FindRoute(Station from, Station to)
    {
        if (from == null || to == null || from == to) return null;

        var dist = new Dictionary<(Station, string), int>();
        var prev = new Dictionary<(Station, string), (Station, string)>();
        var pq = new PriorityQueue<(Station, string), int>();

        foreach (var l in from.Lines) { dist[(from, l)] = 0; pq.Enqueue((from, l), 0); }

        (Station, string)? end = null;
        while (pq.TryDequeue(out var cur, out var d))
        {
            if (d > dist[cur]) continue;
            if (cur.Item1 == to) { end = cur; break; }

            void Relax((Station, string) n, int cost)
            {
                int nd = d + cost;
                if (!dist.TryGetValue(n, out var old) || nd < old)
                {
                    dist[n] = nd;
                    prev[n] = cur;
                    pq.Enqueue(n, nd);
                }
            }

            foreach (var l2 in cur.Item1.Lines)
                if (l2 != cur.Item2) Relax((cur.Item1, l2), 3);

            foreach (var e in adj[cur.Item1])
            {
                var other = e.A == cur.Item1 ? e.B : e.A;
                if (e.Transfer)
                {
                    foreach (var l in other.Lines) Relax((other, l), 5);
                }
                else if (e.Line == cur.Item2)
                {
                    Relax((other, cur.Item2), 2);
                }
            }
        }

        if (end == null) return null;

        var states = new List<(Station, string)>();
        var node = end.Value;
        states.Add(node);
        while (prev.ContainsKey(node)) { node = prev[node]; states.Add(node); }
        states.Reverse();

        var res = new RouteResult { Minutes = dist[end.Value] };
        for (int i = 0; i < states.Count; i++)
        {
            if (res.Path.Count == 0 || res.Path[^1] != states[i].Item1) res.Path.Add(states[i].Item1);
            if (i > 0 && states[i].Item2 != states[i - 1].Item2) res.Transfers++;
        }
        res.Stops = res.Path.Count - 1;
        return res;
    }
}
