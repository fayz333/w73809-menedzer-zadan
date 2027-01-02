using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MenedzerZadan;
using Microsoft.Data.Sqlite;

namespace MenedzerGui;

public class KomentarzRekord
{
    public int Id { get; set; }
    public string ElementId { get; set; } = string.Empty;
    public string Tresc { get; set; } = string.Empty;
    public string DataDodania { get; set; } = string.Empty;
}

public class TagRekord
{
    public int Id { get; set; }
    public string Nazwa { get; set; } = string.Empty;
}

public class DaneZBazy
{
    public Menedzer_Projektow Menedzer { get; init; } = new Menedzer_Projektow();
    public List<Projekt> Projekty { get; init; } = new List<Projekt>();
    public List<Czlonek_Zespolu> Czlonkowie { get; init; } = new List<Czlonek_Zespolu>();
}

public class DatabaseService
{
    public string DbPath { get; }

    public DatabaseService()
    {
        string guiDir = Path.Combine(Directory.GetCurrentDirectory(), "gui");
        DbPath = Directory.Exists(guiDir)
            ? Path.Combine(guiDir, "menedzer.db")
            : Path.Combine(AppContext.BaseDirectory, "menedzer.db");
    }

    private SqliteConnection OtworzPolaczenie()
    {
        SqliteConnection conn = new SqliteConnection($"Data Source={DbPath}");
        conn.Open();
        using SqliteCommand pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return conn;
    }

    public void Inicjalizuj()
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Projekty (
    Kod TEXT PRIMARY KEY,
    Nazwa TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Czlonkowie (
    Login TEXT PRIMARY KEY,
    Imie TEXT NOT NULL,
    Nazwisko TEXT NOT NULL,
    Rola TEXT NOT NULL,
    StawkaGodzinowa REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS ElementyPracy (
    Id TEXT PRIMARY KEY,
    ProjektKod TEXT NOT NULL REFERENCES Projekty(Kod) ON DELETE CASCADE,
    Typ TEXT NOT NULL,
    Tytul TEXT NOT NULL,
    Status TEXT NOT NULL,
    Priorytet TEXT NOT NULL,
    SzacowaneGodziny REAL NOT NULL,
    PrzepracowaneGodziny REAL NOT NULL,
    TerminRealizacji TEXT NOT NULL,
    WykonawcaLogin TEXT NULL REFERENCES Czlonkowie(Login) ON DELETE SET NULL,
    Komponent TEXT NULL,
    SlaGodziny INTEGER NULL,
    MnoznikPilnosci REAL NULL,
    CzasTrwaniaGodz REAL NULL
);

CREATE TABLE IF NOT EXISTS SpotkanieUczestnicy (
    ElementId TEXT NOT NULL REFERENCES ElementyPracy(Id) ON DELETE CASCADE,
    Login TEXT NOT NULL REFERENCES Czlonkowie(Login) ON DELETE CASCADE,
    PRIMARY KEY (ElementId, Login)
);

CREATE TABLE IF NOT EXISTS Komentarze (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ElementId TEXT NOT NULL REFERENCES ElementyPracy(Id) ON DELETE CASCADE,
    Tresc TEXT NOT NULL,
    DataDodania TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Tagi (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Nazwa TEXT NOT NULL
);";
        cmd.ExecuteNonQuery();

        using SqliteCommand countCmd = conn.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM Projekty;";
        long liczba = Convert.ToInt64(countCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        if (liczba == 0)
        {
            ZasiejDane(conn);
        }
    }

    private static void ZasiejDane(SqliteConnection conn)
    {
        using SqliteTransaction tx = conn.BeginTransaction();

        void Exec(string sql, params (string Name, object? Value)[] parameters)
        {
            using SqliteCommand c = conn.CreateCommand();
            c.Transaction = tx;
            c.CommandText = sql;
            foreach ((string name, object? val) in parameters)
            {
                c.Parameters.AddWithValue(name, val ?? DBNull.Value);
            }
            c.ExecuteNonQuery();
        }

        Exec("INSERT INTO Projekty (Kod, Nazwa) VALUES (@k, @n);", ("@k", "PRJ-01"), ("@n", "Portal Zespolu v2"));
        Exec("INSERT INTO Projekty (Kod, Nazwa) VALUES (@k, @n);", ("@k", "PRJ-02"), ("@n", "Aplikacja Mobilna Klienta"));

        Exec("INSERT INTO Czlonkowie VALUES (@l, @i, @n, @r, @s);",
            ("@l", "akowalska"), ("@i", "Anna"), ("@n", "Kowalska"), ("@r", "Lider"), ("@s", 140.0));
        Exec("INSERT INTO Czlonkowie VALUES (@l, @i, @n, @r, @s);",
            ("@l", "dpoleshchuk"), ("@i", "Dmytro"), ("@n", "Poleshchuk"), ("@r", "Developer"), ("@s", 120.0));
        Exec("INSERT INTO Czlonkowie VALUES (@l, @i, @n, @r, @s);",
            ("@l", "mnowak"), ("@i", "Marek"), ("@n", "Nowak"), ("@r", "Tester"), ("@s", 90.0));

        const string insEl = @"
INSERT INTO ElementyPracy
(Id, ProjektKod, Typ, Tytul, Status, Priorytet, SzacowaneGodziny, PrzepracowaneGodziny, TerminRealizacji, WykonawcaLogin, Komponent, SlaGodziny, MnoznikPilnosci, CzasTrwaniaGodz)
VALUES (@id, @pk, @typ, @tyt, @st, @pr, @sg, @pg, @tr, @wl, @komp, @sla, @mn, @ct);";

        Exec(insEl,
            ("@id", "ZAD-01"), ("@pk", "PRJ-01"), ("@typ", "Programistyczne"), ("@tyt", "Autoryzacja JWT"),
            ("@st", "W_Toku"), ("@pr", "Wysoki"), ("@sg", 12.0), ("@pg", 8.5), ("@tr", "2026-12-18"),
            ("@wl", "dpoleshchuk"), ("@komp", "Backend"), ("@sla", null), ("@mn", null), ("@ct", null));

        Exec(insEl,
            ("@id", "ZAD-02"), ("@pk", "PRJ-01"), ("@typ", "Programistyczne"), ("@tyt", "Widok tablicy Kanban"),
            ("@st", "Nowe"), ("@pr", "Sredni"), ("@sg", 10.0), ("@pg", 2.0), ("@tr", "2027-01-12"),
            ("@wl", "akowalska"), ("@komp", "Frontend"), ("@sla", null), ("@mn", null), ("@ct", null));

        Exec(insEl,
            ("@id", "ZAD-03"), ("@pk", "PRJ-01"), ("@typ", "Krytyczne"), ("@tyt", "Blad wycieku pamieci API"),
            ("@st", "W_Toku"), ("@pr", "Krytyczny"), ("@sg", 6.0), ("@pg", 1.0), ("@tr", "2026-12-20"),
            ("@wl", "dpoleshchuk"), ("@komp", "Backend"), ("@sla", 4), ("@mn", 1.5), ("@ct", null));

        Exec(insEl,
            ("@id", "ZAD-04"), ("@pk", "PRJ-01"), ("@typ", "Programistyczne"), ("@tyt", "Testy regresji"),
            ("@st", "Zakonczone"), ("@pr", "Sredni"), ("@sg", 4.0), ("@pg", 4.0), ("@tr", "2026-12-31"),
            ("@wl", "mnowak"), ("@komp", "Rdzen"), ("@sla", null), ("@mn", null), ("@ct", null));

        Exec(insEl,
            ("@id", "ZAD-05"), ("@pk", "PRJ-01"), ("@typ", "Programistyczne"), ("@tyt", "Stary eksport XML"),
            ("@st", "Anulowane"), ("@pr", "Sredni"), ("@sg", 5.0), ("@pg", 0.5), ("@tr", "2026-12-15"),
            ("@wl", "mnowak"), ("@komp", "Integracje"), ("@sla", null), ("@mn", null), ("@ct", null));

        Exec(insEl,
            ("@id", "SPT-01"), ("@pk", "PRJ-01"), ("@typ", "Spotkanie"), ("@tyt", "Przeglad sprintu"),
            ("@st", "Nowe"), ("@pr", "Sredni"), ("@sg", 0.0), ("@pg", 0.0), ("@tr", "2027-01-08"),
            ("@wl", null), ("@komp", null), ("@sla", null), ("@mn", null), ("@ct", 1.5));

        Exec(insEl,
            ("@id", "ZAD-06"), ("@pk", "PRJ-02"), ("@typ", "Programistyczne"), ("@tyt", "Logowanie biometryczne"),
            ("@st", "Nowe"), ("@pr", "Wysoki"), ("@sg", 8.0), ("@pg", 0.0), ("@tr", "2027-01-18"),
            ("@wl", "dpoleshchuk"), ("@komp", "Mobile"), ("@sla", null), ("@mn", null), ("@ct", null));

        Exec("INSERT INTO SpotkanieUczestnicy VALUES ('SPT-01', 'akowalska');");
        Exec("INSERT INTO SpotkanieUczestnicy VALUES ('SPT-01', 'dpoleshchuk');");
        Exec("INSERT INTO SpotkanieUczestnicy VALUES ('SPT-01', 'mnowak');");

        Exec("INSERT INTO Komentarze (ElementId, Tresc, DataDodania) VALUES (@e, @t, @d);",
            ("@e", "ZAD-01"), ("@t", "Dodano obsluge refresh tokena."), ("@d", "2026-12-16"));
        Exec("INSERT INTO Komentarze (ElementId, Tresc, DataDodania) VALUES (@e, @t, @d);",
            ("@e", "ZAD-01"), ("@t", "Wymagany code review."), ("@d", "2026-12-19"));
        Exec("INSERT INTO Komentarze (ElementId, Tresc, DataDodania) VALUES (@e, @t, @d);",
            ("@e", "ZAD-03"), ("@t", "Priorytet maksymalny - analiza profilu pamieci."), ("@d", "2026-12-20"));

        string[] tagi = { "backend", "api", "backend", "ui", "api", "backend", "testy" };
        foreach (string tag in tagi)
        {
            Exec("INSERT INTO Tagi (Nazwa) VALUES (@n);", ("@n", tag));
        }

        tx.Commit();
    }

    public DaneZBazy ZaladujDane()
    {
        using SqliteConnection conn = OtworzPolaczenie();
        Menedzer_Projektow menedzer = new Menedzer_Projektow();
        List<Projekt> projekty = new List<Projekt>();
        List<Czlonek_Zespolu> czlonkowie = new List<Czlonek_Zespolu>();
        Dictionary<string, Czlonek_Zespolu> czlonkowieMap = new Dictionary<string, Czlonek_Zespolu>();
        Dictionary<string, Projekt> projektyMap = new Dictionary<string, Projekt>();

        using (SqliteCommand cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Login, Imie, Nazwisko, Rola, StawkaGodzinowa FROM Czlonkowie ORDER BY Login;";
            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                Rola_Czlonka rola = Enum.TryParse(r.GetString(3), out Rola_Czlonka parsed) ? parsed : Rola_Czlonka.Developer;
                decimal stawka = Math.Round(Convert.ToDecimal(r.GetDouble(4), CultureInfo.InvariantCulture), 2);
                Czlonek_Zespolu cz = new Czlonek_Zespolu(r.GetString(1), r.GetString(2), r.GetString(0), rola, stawka);
                czlonkowie.Add(cz);
                czlonkowieMap[cz.Login] = cz;
                menedzer.Dodaj_Czlonka(cz);
            }
        }

        using (SqliteCommand cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Kod, Nazwa FROM Projekty ORDER BY Kod;";
            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                Projekt p = new Projekt(r.GetString(0), r.GetString(1));
                projekty.Add(p);
                projektyMap[p.Kod] = p;
                menedzer.Dodaj_Projekt(p);
            }
        }

        Dictionary<string, List<string>> uczestnicyMap = new Dictionary<string, List<string>>();
        using (SqliteCommand cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT ElementId, Login FROM SpotkanieUczestnicy ORDER BY Login;";
            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                string elId = r.GetString(0);
                if (!uczestnicyMap.TryGetValue(elId, out List<string>? lista))
                {
                    lista = new List<string>();
                    uczestnicyMap[elId] = lista;
                }
                lista.Add(r.GetString(1));
            }
        }

        using (SqliteCommand cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
SELECT Id, ProjektKod, Typ, Tytul, Status, Priorytet, SzacowaneGodziny, PrzepracowaneGodziny,
       TerminRealizacji, WykonawcaLogin, Komponent, SlaGodziny, MnoznikPilnosci, CzasTrwaniaGodz
FROM ElementyPracy
ORDER BY Id;";
            using SqliteDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                string id = r.GetString(0);
                string projKod = r.GetString(1);
                if (!projektyMap.TryGetValue(projKod, out Projekt? proj))
                    continue;

                string typ = r.GetString(2);
                string tytul = r.GetString(3);
                Status_Zadania status = Enum.TryParse(r.GetString(4), out Status_Zadania st) ? st : Status_Zadania.Nowe;
                Priorytet_Zadania priorytet = Enum.TryParse(r.GetString(5), out Priorytet_Zadania pr) ? pr : Priorytet_Zadania.Sredni;
                decimal szac = Math.Round(Convert.ToDecimal(r.GetDouble(6), CultureInfo.InvariantCulture), 2);
                decimal przeprac = Math.Round(Convert.ToDecimal(r.GetDouble(7), CultureInfo.InvariantCulture), 2);
                string terminStr = r.GetString(8);
                DateTime termin = DateTime.TryParseExact(terminStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate)
                    ? parsedDate
                    : DateTime.Today;
                string? wykLogin = r.IsDBNull(9) ? null : r.GetString(9);
                string komponent = r.IsDBNull(10) ? "Rdzen" : r.GetString(10);

                if (typ == "Krytyczne")
                {
                    int sla = r.IsDBNull(11) ? 4 : r.GetInt32(11);
                    decimal mn = r.IsDBNull(12) ? 1.5M : Math.Round(Convert.ToDecimal(r.GetDouble(12), CultureInfo.InvariantCulture), 2);
                    Zadanie_Krytyczne zk = new Zadanie_Krytyczne(id, tytul, status, szac, termin, komponent, sla, mn);
                    zk.Przepracowane_Godziny = przeprac;
                    if (wykLogin != null && czlonkowieMap.TryGetValue(wykLogin, out Czlonek_Zespolu? w))
                        zk.Przypisz_Do(w);
                    proj.Dodaj_Element(zk);
                }
                else if (typ == "Spotkanie")
                {
                    decimal czas = r.IsDBNull(13) ? 1.0M : Math.Round(Convert.ToDecimal(r.GetDouble(13), CultureInfo.InvariantCulture), 2);
                    Spotkanie_Projektowe sp = new Spotkanie_Projektowe(id, tytul, status, termin, czas);
                    if (uczestnicyMap.TryGetValue(id, out List<string>? loginy))
                    {
                        foreach (string l in loginy)
                        {
                            if (czlonkowieMap.TryGetValue(l, out Czlonek_Zespolu? osoba))
                                sp.Dodaj_Uczestnika(osoba);
                        }
                    }
                    proj.Dodaj_Element(sp);
                }
                else
                {
                    Zadanie_Programistyczne zp = new Zadanie_Programistyczne(id, tytul, status, priorytet, szac, termin, komponent);
                    zp.Przepracowane_Godziny = przeprac;
                    if (wykLogin != null && czlonkowieMap.TryGetValue(wykLogin, out Czlonek_Zespolu? w))
                        zp.Przypisz_Do(w);
                    proj.Dodaj_Element(zp);
                }
            }
        }

        return new DaneZBazy
        {
            Menedzer = menedzer,
            Projekty = projekty,
            Czlonkowie = czlonkowie
        };
    }

    // --- CRUD: Projekty ---
    public void DodajProjekt(string kod, string nazwa)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Projekty (Kod, Nazwa) VALUES (@k, @n);";
        cmd.Parameters.AddWithValue("@k", kod);
        cmd.Parameters.AddWithValue("@n", nazwa);
        cmd.ExecuteNonQuery();
    }

    public void AktualizujProjekt(string kod, string nowaNazwa)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Projekty SET Nazwa = @n WHERE Kod = @k;";
        cmd.Parameters.AddWithValue("@k", kod);
        cmd.Parameters.AddWithValue("@n", nowaNazwa);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono projektu o kodzie '{kod}'.");
    }

    public void UsunProjekt(string kod)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Projekty WHERE Kod = @k;";
        cmd.Parameters.AddWithValue("@k", kod);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono projektu o kodzie '{kod}'.");
    }

    // --- CRUD: Czlonkowie ---
    public void DodajCzlonka(Czlonek_Zespolu cz)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Czlonkowie (Login, Imie, Nazwisko, Rola, StawkaGodzinowa) VALUES (@l, @i, @n, @r, @s);";
        cmd.Parameters.AddWithValue("@l", cz.Login);
        cmd.Parameters.AddWithValue("@i", cz.Imie);
        cmd.Parameters.AddWithValue("@n", cz.Nazwisko);
        cmd.Parameters.AddWithValue("@r", cz.Rola.ToString());
        cmd.Parameters.AddWithValue("@s", (double)cz.Stawka_Godzinowa);
        cmd.ExecuteNonQuery();
    }

    public void AktualizujCzlonka(Czlonek_Zespolu cz)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Czlonkowie SET Imie = @i, Nazwisko = @n, Rola = @r, StawkaGodzinowa = @s WHERE Login = @l;";
        cmd.Parameters.AddWithValue("@l", cz.Login);
        cmd.Parameters.AddWithValue("@i", cz.Imie);
        cmd.Parameters.AddWithValue("@n", cz.Nazwisko);
        cmd.Parameters.AddWithValue("@r", cz.Rola.ToString());
        cmd.Parameters.AddWithValue("@s", (double)cz.Stawka_Godzinowa);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono czlonka o loginie '{cz.Login}'.");
    }

    public void UsunCzlonka(string login)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Czlonkowie WHERE Login = @l;";
        cmd.Parameters.AddWithValue("@l", login);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono czlonka o loginie '{login}'.");
    }

    // --- CRUD: ElementyPracy ---
    public void DodajElement(string projektKod, Element_Pracy el, IEnumerable<string>? uczestnicyLoginy = null)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteTransaction tx = conn.BeginTransaction();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
INSERT INTO ElementyPracy
(Id, ProjektKod, Typ, Tytul, Status, Priorytet, SzacowaneGodziny, PrzepracowaneGodziny, TerminRealizacji, WykonawcaLogin, Komponent, SlaGodziny, MnoznikPilnosci, CzasTrwaniaGodz)
VALUES (@id, @pk, @typ, @tyt, @st, @pr, @sg, @pg, @tr, @wl, @komp, @sla, @mn, @ct);";
        WypelnijParametryElementu(cmd, projektKod, el);
        cmd.ExecuteNonQuery();

        if (el is Spotkanie_Projektowe && uczestnicyLoginy != null)
        {
            ZapiszUczestnikow(conn, tx, el.Id, uczestnicyLoginy);
        }

        tx.Commit();
    }

    public void AktualizujElement(string projektKod, Element_Pracy el, IEnumerable<string>? uczestnicyLoginy = null)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteTransaction tx = conn.BeginTransaction();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
UPDATE ElementyPracy
SET ProjektKod = @pk,
    Typ = @typ,
    Tytul = @tyt,
    Status = @st,
    Priorytet = @pr,
    SzacowaneGodziny = @sg,
    PrzepracowaneGodziny = @pg,
    TerminRealizacji = @tr,
    WykonawcaLogin = @wl,
    Komponent = @komp,
    SlaGodziny = @sla,
    MnoznikPilnosci = @mn,
    CzasTrwaniaGodz = @ct
WHERE Id = @id;";
        WypelnijParametryElementu(cmd, projektKod, el);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono elementu o ID '{el.Id}'.");

        using (SqliteCommand del = conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM SpotkanieUczestnicy WHERE ElementId = @id;";
            del.Parameters.AddWithValue("@id", el.Id);
            del.ExecuteNonQuery();
        }

        if (el is Spotkanie_Projektowe && uczestnicyLoginy != null)
        {
            ZapiszUczestnikow(conn, tx, el.Id, uczestnicyLoginy);
        }

        tx.Commit();
    }

    private static void WypelnijParametryElementu(SqliteCommand cmd, string projektKod, Element_Pracy el)
    {
        string typ = el switch
        {
            Zadanie_Krytyczne => "Krytyczne",
            Spotkanie_Projektowe => "Spotkanie",
            _ => "Programistyczne"
        };

        cmd.Parameters.AddWithValue("@id", el.Id);
        cmd.Parameters.AddWithValue("@pk", projektKod);
        cmd.Parameters.AddWithValue("@typ", typ);
        cmd.Parameters.AddWithValue("@tyt", el.Tytul);
        cmd.Parameters.AddWithValue("@st", el.Status.ToString());

        if (el is Zadanie_Krytyczne zk)
        {
            cmd.Parameters.AddWithValue("@pr", zk.Priorytet_Efektywny().ToString());
            cmd.Parameters.AddWithValue("@sg", (double)zk.Szacowane_Godziny);
            cmd.Parameters.AddWithValue("@pg", (double)zk.Przepracowane_Godziny);
            cmd.Parameters.AddWithValue("@tr", zk.Termin_Realizacji.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("@wl", (object?)zk.Wykonawca?.Login ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@komp", zk.Komponent);
            cmd.Parameters.AddWithValue("@sla", zk.Sla_Godziny);
            cmd.Parameters.AddWithValue("@mn", (double)zk.Mnoznik_Pilnosci);
            cmd.Parameters.AddWithValue("@ct", DBNull.Value);
        }
        else if (el is Zadanie_Programistyczne zp)
        {
            cmd.Parameters.AddWithValue("@pr", zp.Priorytet.ToString());
            cmd.Parameters.AddWithValue("@sg", (double)zp.Szacowane_Godziny);
            cmd.Parameters.AddWithValue("@pg", (double)zp.Przepracowane_Godziny);
            cmd.Parameters.AddWithValue("@tr", zp.Termin_Realizacji.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("@wl", (object?)zp.Wykonawca?.Login ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@komp", zp.Komponent);
            cmd.Parameters.AddWithValue("@sla", DBNull.Value);
            cmd.Parameters.AddWithValue("@mn", DBNull.Value);
            cmd.Parameters.AddWithValue("@ct", DBNull.Value);
        }
        else if (el is Spotkanie_Projektowe sp)
        {
            cmd.Parameters.AddWithValue("@pr", Priorytet_Zadania.Sredni.ToString());
            cmd.Parameters.AddWithValue("@sg", 0.0);
            cmd.Parameters.AddWithValue("@pg", 0.0);
            cmd.Parameters.AddWithValue("@tr", sp.Termin_Realizacji.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("@wl", DBNull.Value);
            cmd.Parameters.AddWithValue("@komp", DBNull.Value);
            cmd.Parameters.AddWithValue("@sla", DBNull.Value);
            cmd.Parameters.AddWithValue("@mn", DBNull.Value);
            cmd.Parameters.AddWithValue("@ct", (double)sp.Czas_Trwania_Godz);
        }
    }

    private static void ZapiszUczestnikow(SqliteConnection conn, SqliteTransaction tx, string elementId, IEnumerable<string> loginy)
    {
        HashSet<string> istniejacy = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (SqliteCommand q = conn.CreateCommand())
        {
            q.Transaction = tx;
            q.CommandText = "SELECT Login FROM Czlonkowie;";
            using SqliteDataReader r = q.ExecuteReader();
            while (r.Read())
                istniejacy.Add(r.GetString(0));
        }

        foreach (string login in loginy.Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!istniejacy.Contains(login))
                continue;
            using SqliteCommand ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = "INSERT OR IGNORE INTO SpotkanieUczestnicy (ElementId, Login) VALUES (@e, @l);";
            ins.Parameters.AddWithValue("@e", elementId);
            ins.Parameters.AddWithValue("@l", login);
            ins.ExecuteNonQuery();
        }
    }

    public void UsunElement(string id)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ElementyPracy WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono elementu o ID '{id}'.");
    }

    public int UsunAnulowane(string projektKod)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ElementyPracy WHERE ProjektKod = @pk AND Status = 'Anulowane';";
        cmd.Parameters.AddWithValue("@pk", projektKod);
        return cmd.ExecuteNonQuery();
    }

    public List<string> PobierzWszystkieIdElementow()
    {
        List<string> ids = new List<string>();
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id FROM ElementyPracy ORDER BY Id;";
        using SqliteDataReader r = cmd.ExecuteReader();
        while (r.Read())
            ids.Add(r.GetString(0));
        return ids;
    }

    // --- CRUD: Komentarze ---
    public List<KomentarzRekord> PobierzKomentarze(string? elementId = null)
    {
        List<KomentarzRekord> lista = new List<KomentarzRekord>();
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        if (string.IsNullOrEmpty(elementId))
        {
            cmd.CommandText = "SELECT Id, ElementId, Tresc, DataDodania FROM Komentarze ORDER BY ElementId, Id;";
        }
        else
        {
            cmd.CommandText = "SELECT Id, ElementId, Tresc, DataDodania FROM Komentarze WHERE ElementId = @e ORDER BY Id;";
            cmd.Parameters.AddWithValue("@e", elementId);
        }

        using SqliteDataReader r = cmd.ExecuteReader();
        while (r.Read())
        {
            lista.Add(new KomentarzRekord
            {
                Id = r.GetInt32(0),
                ElementId = r.GetString(1),
                Tresc = r.GetString(2),
                DataDodania = r.GetString(3)
            });
        }
        return lista;
    }

    public void DodajKomentarz(string elementId, string tresc)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Komentarze (ElementId, Tresc, DataDodania) VALUES (@e, @t, @d);";
        cmd.Parameters.AddWithValue("@e", elementId);
        cmd.Parameters.AddWithValue("@t", tresc);
        cmd.Parameters.AddWithValue("@d", DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        cmd.ExecuteNonQuery();
    }

    public void AktualizujKomentarz(int id, string tresc)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Komentarze SET Tresc = @t WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@t", tresc);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono komentarza o ID {id}.");
    }

    public void UsunKomentarz(int id)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Komentarze WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono komentarza o ID {id}.");
    }

    // --- CRUD: Tagi ---
    public List<TagRekord> PobierzTagi()
    {
        List<TagRekord> lista = new List<TagRekord>();
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Nazwa FROM Tagi ORDER BY Id;";
        using SqliteDataReader r = cmd.ExecuteReader();
        while (r.Read())
        {
            lista.Add(new TagRekord { Id = r.GetInt32(0), Nazwa = r.GetString(1) });
        }
        return lista;
    }

    public void DodajTag(string nazwa)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Tagi (Nazwa) VALUES (@n);";
        cmd.Parameters.AddWithValue("@n", nazwa.Trim().ToLowerInvariant());
        cmd.ExecuteNonQuery();
    }

    public void UsunTag(int id)
    {
        using SqliteConnection conn = OtworzPolaczenie();
        using SqliteCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Tagi WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException($"Nie znaleziono tagu o ID {id}.");
    }
}
