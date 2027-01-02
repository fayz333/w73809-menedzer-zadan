using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using MenedzerZadan;

namespace MenedzerGui;

public partial class MainWindow : Window
{
    private readonly DatabaseService _db = new DatabaseService();
    private Menedzer_Projektow _menedzer = new Menedzer_Projektow();
    private List<Projekt> _projekty = new List<Projekt>();
    private List<Czlonek_Zespolu> _czlonkowie = new List<Czlonek_Zespolu>();
    private List<Element_Pracy> _biezaceElementy = new List<Element_Pracy>();
    private List<KomentarzRekord> _biezaceKomentarze = new List<KomentarzRekord>();
    private List<TagRekord> _biezaceTagi = new List<TagRekord>();

    private bool _isRefreshing = false;
    private bool _tylkoPoTerminie = false;
    private string? _wybranyProjektKod = null;
    private int? _wybranyKomentarzId = null;

    public MainWindow()
    {
        InitializeComponent();

        CmbElTyp.ItemsSource = new[] { "Programistyczne", "Krytyczne", "Spotkanie" };
        CmbElTyp.SelectedIndex = 0;
        CmbElStatus.ItemsSource = Enum.GetNames<Status_Zadania>();
        CmbElStatus.SelectedIndex = 0;
        CmbElPriorytet.ItemsSource = Enum.GetNames<Priorytet_Zadania>();
        CmbElPriorytet.SelectedIndex = 1;
        CmbCzRola.ItemsSource = Enum.GetNames<Rola_Czlonka>();
        CmbCzRola.SelectedIndex = 0;

        TxtElTermin.Text = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        TxtElSzacGodz.Text = "8.0";
        TxtElPrzepracGodz.Text = "0.0";
        TxtElSla.Text = "4";
        TxtElMnoznik.Text = "1.5";
        TxtElCzasSpotkania.Text = "1.0";

        try
        {
            _db.Inicjalizuj();
            TxtDbPath.Text = $"SQLite: {_db.DbPath}";
            OdswiezWszystko();
            TxtKonsolaWynik.Text = UruchomRaportZBazyTekst();
            UstawStatus("Wczytano dane z bazy SQLite.", false);
        }
        catch (Exception ex)
        {
            UstawStatus($"Błąd inicjalizacji bazy: {ex.Message}", true);
        }
    }

    private void UstawStatus(string komunikat, bool blad)
    {
        TxtStatus.Text = blad ? $"[Błąd] {komunikat}" : $"[OK] {komunikat}";
        TxtStatus.Foreground = new SolidColorBrush(Color.Parse(blad ? "#B91C1C" : "#0F172A"));
    }

    private void OdswiezWszystko()
    {
        _isRefreshing = true;
        try
        {
            DaneZBazy dane = _db.ZaladujDane();
            _menedzer = dane.Menedzer;
            _projekty = dane.Projekty;
            _czlonkowie = dane.Czlonkowie;

            // Projekty ComboBox
            List<string> projItems = _projekty.Select(p => $"{p.Kod} - {p.Nazwa}").ToList();
            CmbProjekt.ItemsSource = projItems;

            int projIdx = 0;
            if (_wybranyProjektKod != null)
            {
                int found = _projekty.FindIndex(p => p.Kod == _wybranyProjektKod);
                if (found >= 0) projIdx = found;
            }
            if (_projekty.Count > 0)
            {
                CmbProjekt.SelectedIndex = projIdx;
                _wybranyProjektKod = _projekty[projIdx].Kod;
                TxtProjKod.Text = _projekty[projIdx].Kod;
                TxtProjNazwa.Text = _projekty[projIdx].Nazwa;
            }
            else
            {
                _wybranyProjektKod = null;
                TxtProjKod.Text = string.Empty;
                TxtProjNazwa.Text = string.Empty;
            }

            // Wykonawcy ComboBox
            List<string> wykonawcy = new List<string> { "(brak)" };
            wykonawcy.AddRange(_czlonkowie.Select(c => c.Login));
            string? prevWyk = CmbElWykonawca.SelectedItem as string;
            CmbElWykonawca.ItemsSource = wykonawcy;
            CmbElWykonawca.SelectedItem = prevWyk != null && wykonawcy.Contains(prevWyk) ? prevWyk : "(brak)";

            // Filtr komentarzy
            List<string> komFiltry = new List<string> { "Wszystkie" };
            komFiltry.AddRange(_db.PobierzWszystkieIdElementow());
            string? prevKom = CmbKomFiltr.SelectedItem as string;
            CmbKomFiltr.ItemsSource = komFiltry;
            CmbKomFiltr.SelectedItem = prevKom != null && komFiltry.Contains(prevKom) ? prevKom : "Wszystkie";

            OdswiezListeElementow();
            OdswiezListeZespolu();
            OdswiezListeKomentarzy();
            OdswiezListeTagow();
            AktualizujStatystyki();
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private void OdswiezListeElementow()
    {
        List<ListBoxItem> wiersze = new List<ListBoxItem>();
        _biezaceElementy.Clear();

        Projekt? proj = _wybranyProjektKod != null ? _menedzer[_wybranyProjektKod] : null;
        if (proj != null)
        {
            List<Element_Pracy> zrodlo = _tylkoPoTerminie
                ? proj.Pobierz_Po_Terminie(DateTime.Today)
                : proj.Pobierz_Wszystkie();

            foreach (Element_Pracy el in zrodlo)
            {
                _biezaceElementy.Add(el);
                bool poTerminie = el is I_Terminowy t && t.Czy_Po_Terminie(DateTime.Today);
                wiersze.Add(ZbudujWierszElementu(el, poTerminie));
            }
        }

        LbElementy.ItemsSource = wiersze;

        int liczbaWszystkich = proj?.Liczba_Elementow ?? 0;
        int liczbaZaleglych = proj?.Pobierz_Po_Terminie(DateTime.Today).Count ?? 0;
        decimal budzet = proj?.Oblicz_Calkowity_Koszt() ?? 0M;

        TxtKpiElementy.Text = $"Elementy: {liczbaWszystkich}";
        TxtKpiZalegle.Text = $"Po terminie: {liczbaZaleglych}";
        TxtKpiBudzet.Text = $"Budżet: {budzet:0.00} zł";
    }

    private static ListBoxItem ZbudujWierszElementu(Element_Pracy el, bool poTerminie)
    {
        Grid grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(76)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(170)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(112)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(92)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(98)));

        TextBlock idTxt = new TextBlock
        {
            Text = el.Id,
            FontWeight = FontWeight.Bold,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.Parse(el is Zadanie_Krytyczne ? "#B91C1C" : "#0F172A")),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(idTxt, 0);
        grid.Children.Add(idTxt);

        TextBlock opisTxt = new TextBlock
        {
            Text = el.Opis_Krotki(),
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.Parse(el is Zadanie_Krytyczne ? "#991B1B" : "#475569")),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 6, 0)
        };
        Grid.SetColumn(opisTxt, 1);
        grid.Children.Add(opisTxt);

        TextBlock tytulTxt = new TextBlock
        {
            Text = poTerminie ? $"{el.Tytul}  [PO TERMINIE]" : el.Tytul,
            FontSize = 12,
            FontWeight = poTerminie ? FontWeight.SemiBold : FontWeight.Normal,
            Foreground = new SolidColorBrush(Color.Parse(poTerminie ? "#DC2626" : "#0F172A")),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 6, 0)
        };
        Grid.SetColumn(tytulTxt, 2);
        grid.Children.Add(tytulTxt);

        (string bg, string fg) = el.Status switch
        {
            Status_Zadania.Zakonczone => ("#DCFCE7", "#166534"),
            Status_Zadania.W_Toku => ("#DBEAFE", "#1D4ED8"),
            Status_Zadania.Do_Weryfikacji => ("#FEF9C3", "#854D0E"),
            Status_Zadania.Anulowane => ("#F1F5F9", "#64748B"),
            _ => ("#EDE9FE", "#5B21B6")
        };

        Border badge = new Border
        {
            Background = new SolidColorBrush(Color.Parse(bg)),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 2),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = el.Status.ToString(),
                FontSize = 11,
                FontWeight = FontWeight.SemiBold,
                Foreground = new SolidColorBrush(Color.Parse(fg))
            }
        };
        Grid.SetColumn(badge, 3);
        grid.Children.Add(badge);

        string termin = el is I_Terminowy t ? t.Termin_Realizacji.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "—";
        TextBlock termTxt = new TextBlock
        {
            Text = termin,
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.Parse(poTerminie ? "#DC2626" : "#334155")),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(termTxt, 4);
        grid.Children.Add(termTxt);

        TextBlock kosztTxt = new TextBlock
        {
            Text = $"{el.Oblicz_Szacowany_Koszt():0.00} zł",
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = new SolidColorBrush(Color.Parse("#0F172A")),
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(kosztTxt, 5);
        grid.Children.Add(kosztTxt);

        Border rowBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse(poTerminie ? "#FEF2F2" : "#FFFFFF")),
            BorderBrush = new SolidColorBrush(Color.Parse(poTerminie ? "#FECACA" : "#E2E8F0")),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(8, 6),
            Child = grid
        };

        return new ListBoxItem
        {
            Content = rowBorder,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 1),
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
    }

    private void OdswiezListeZespolu()
    {
        List<ListBoxItem> wiersze = new List<ListBoxItem>();
        foreach (Czlonek_Zespolu cz in _czlonkowie)
        {
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(130)));
            grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(120)));
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(120)));

            TextBlock login = new TextBlock { Text = cz.Login, FontWeight = FontWeight.Bold, FontSize = 12, Foreground = new SolidColorBrush(Color.Parse("#0F172A")) };
            Grid.SetColumn(login, 0);
            grid.Children.Add(login);

            TextBlock imie = new TextBlock { Text = cz.Pelne_Imie, FontSize = 12, Foreground = new SolidColorBrush(Color.Parse("#1E293B")) };
            Grid.SetColumn(imie, 1);
            grid.Children.Add(imie);

            TextBlock rola = new TextBlock { Text = cz.Rola.ToString(), FontSize = 12, Foreground = new SolidColorBrush(Color.Parse("#2563EB")), FontWeight = FontWeight.SemiBold };
            Grid.SetColumn(rola, 2);
            grid.Children.Add(rola);

            TextBlock stawka = new TextBlock { Text = $"{cz.Stawka_Godzinowa:0.00} zł/h", FontSize = 12, FontWeight = FontWeight.SemiBold, TextAlignment = TextAlignment.Right, Foreground = new SolidColorBrush(Color.Parse("#15803D")) };
            Grid.SetColumn(stawka, 3);
            grid.Children.Add(stawka);

            wiersze.Add(new ListBoxItem
            {
                Content = new Border
                {
                    BorderBrush = new SolidColorBrush(Color.Parse("#E2E8F0")),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(8, 7),
                    Child = grid
                },
                Padding = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            });
        }
        LbZespol.ItemsSource = wiersze;
    }

    private void OdswiezListeKomentarzy()
    {
        string? filtr = CmbKomFiltr.SelectedItem as string;
        string? elementId = string.IsNullOrEmpty(filtr) || filtr == "Wszystkie" ? null : filtr;
        _biezaceKomentarze = _db.PobierzKomentarze(elementId);

        List<string> linie = _biezaceKomentarze
            .Select(k => $"[#{k.Id}] {k.ElementId} ({k.DataDodania}): {k.Tresc}")
            .ToList();
        LbKomentarze.ItemsSource = linie;
    }

    private void OdswiezListeTagow()
    {
        _biezaceTagi = _db.PobierzTagi();
        LbTagi.ItemsSource = _biezaceTagi.Select(t => $"[#{t.Id}] {t.Nazwa}").ToList();

        Analizator_Tagow analizator = new Analizator_Tagow(_biezaceTagi.Select(t => t.Nazwa));
        analizator.Przelicz_Wystapienia();
        Dictionary<string, int> wyniki = analizator.Pobierz_Wyniki();
        if (wyniki.Count == 0)
        {
            TxtTagPodsumowanie.Text = "Brak tagów w bazie.";
        }
        else
        {
            TxtTagPodsumowanie.Text = string.Join("\n", wyniki
                .OrderByDescending(p => p.Value)
                .ThenBy(p => p.Key)
                .Select(p => $"#{p.Key}: {p.Value}"));
        }
    }

    private void AktualizujStatystyki()
    {
        Projekt? proj = _wybranyProjektKod != null ? _menedzer[_wybranyProjektKod] : null;
        if (proj == null)
        {
            TxtStatLiczba.Text = "0";
            TxtStatSuma.Text = "0.0 h";
            TxtStatSrednia.Text = "0.00 h";
            TxtStatMinMax.Text = "0.0 / 0.0 h";
            TxtStatBudzet.Text = "0.00 zł";
            return;
        }

        List<decimal> godziny = proj.Pobierz_Wszystkie()
            .OfType<Zadanie_Bazowe>()
            .Select(z => z.Przepracowane_Godziny)
            .ToList();

        TxtStatLiczba.Text = proj.Liczba_Elementow.ToString(CultureInfo.InvariantCulture);
        TxtStatBudzet.Text = $"{proj.Oblicz_Calkowity_Koszt():0.00} zł";

        if (godziny.Count == 0)
        {
            TxtStatSuma.Text = "0.0 h";
            TxtStatSrednia.Text = "0.00 h";
            TxtStatMinMax.Text = "0.0 / 0.0 h";
        }
        else
        {
            decimal suma = godziny.Sum();
            decimal srednia = suma / godziny.Count;
            TxtStatSuma.Text = $"{suma:0.0} h";
            TxtStatSrednia.Text = $"{srednia:0.00} h";
            TxtStatMinMax.Text = $"{godziny.Min():0.0} / {godziny.Max():0.0} h";
        }
    }

    // --- Zdarzenia: Projekty ---
    private void OnProjektChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isRefreshing) return;
        int idx = CmbProjekt.SelectedIndex;
        if (idx >= 0 && idx < _projekty.Count)
        {
            _wybranyProjektKod = _projekty[idx].Kod;
            TxtProjKod.Text = _projekty[idx].Kod;
            TxtProjNazwa.Text = _projekty[idx].Nazwa;
            OdswiezListeElementow();
            AktualizujStatystyki();
        }
    }

    private void OnProjDodajClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            string kod = (TxtProjKod.Text ?? "").Trim();
            string nazwa = (TxtProjNazwa.Text ?? "").Trim();
            if (kod.Length == 0 || nazwa.Length == 0)
                throw new ArgumentException("Podaj kod oraz nazwę projektu.");

            _db.DodajProjekt(kod, nazwa);
            _wybranyProjektKod = kod;
            OdswiezWszystko();
            UstawStatus($"Dodano projekt {kod} ({nazwa}) do SQLite.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnProjEdytujClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            string kod = (TxtProjKod.Text ?? "").Trim();
            string nazwa = (TxtProjNazwa.Text ?? "").Trim();
            if (kod.Length == 0 || nazwa.Length == 0)
                throw new ArgumentException("Podaj kod i nową nazwę projektu.");

            _db.AktualizujProjekt(kod, nazwa);
            _wybranyProjektKod = kod;
            OdswiezWszystko();
            UstawStatus($"Zaktualizowano nazwę projektu {kod}.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnProjUsunClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            string kod = (TxtProjKod.Text ?? "").Trim();
            if (kod.Length == 0)
                throw new ArgumentException("Wybierz lub wpisz kod projektu do usunięcia.");

            _db.UsunProjekt(kod);
            _wybranyProjektKod = null;
            OdswiezWszystko();
            UstawStatus($"Usunięto projekt {kod} z SQLite.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    // --- Zdarzenia: Elementy pracy ---
    private void OnFiltrZalegleClick(object? sender, RoutedEventArgs e)
    {
        _tylkoPoTerminie = !_tylkoPoTerminie;
        BtnFiltrZalegle.Content = _tylkoPoTerminie ? "Pokaż wszystkie elementy" : "Pokaż tylko po terminie";
        BtnFiltrZalegle.Background = new SolidColorBrush(Color.Parse(_tylkoPoTerminie ? "#DC2626" : "#E2E8F0"));
        BtnFiltrZalegle.Foreground = new SolidColorBrush(Color.Parse(_tylkoPoTerminie ? "#FFFFFF" : "#0F172A"));
        OdswiezListeElementow();
    }

    private void OnUsunAnulowaneClick(object? sender, RoutedEventArgs e)
    {
        if (_wybranyProjektKod == null) return;
        try
        {
            Projekt? proj = _menedzer[_wybranyProjektKod];
            int usunieteWObj = proj?.Usun_Anulowane() ?? 0;
            int usunieteWDb = _db.UsunAnulowane(_wybranyProjektKod);
            OdswiezWszystko();
            UstawStatus($"Usunięto anulowane elementy: {usunieteWObj} (w SQLite: {usunieteWDb}).", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnOdswiezClick(object? sender, RoutedEventArgs e)
    {
        OdswiezWszystko();
        UstawStatus("Odświeżono wszystkie dane z bazy SQLite.", false);
    }

    private void OnElTypChanged(object? sender, SelectionChangedEventArgs e)
    {
        AktualizujWidocznoscPolTypu();
    }

    private void AktualizujWidocznoscPolTypu()
    {
        string typ = CmbElTyp.SelectedItem as string ?? "Programistyczne";
        PanelZadanie.IsVisible = typ != "Spotkanie";
        PanelKrytyczne.IsVisible = typ == "Krytyczne";
        PanelSpotkanie.IsVisible = typ == "Spotkanie";
    }

    private void OnElementSelected(object? sender, SelectionChangedEventArgs e)
    {
        int idx = LbElementy.SelectedIndex;
        if (idx < 0 || idx >= _biezaceElementy.Count) return;

        Element_Pracy el = _biezaceElementy[idx];
        TxtElId.Text = el.Id;
        TxtElTytul.Text = el.Tytul;
        CmbElStatus.SelectedItem = el.Status.ToString();

        if (el is Zadanie_Krytyczne zk)
        {
            CmbElTyp.SelectedItem = "Krytyczne";
            CmbElPriorytet.SelectedItem = Priorytet_Zadania.Krytyczny.ToString();
            TxtElTermin.Text = zk.Termin_Realizacji.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtElSzacGodz.Text = zk.Szacowane_Godziny.ToString("0.0", CultureInfo.InvariantCulture);
            TxtElPrzepracGodz.Text = zk.Przepracowane_Godziny.ToString("0.0", CultureInfo.InvariantCulture);
            CmbElWykonawca.SelectedItem = zk.Wykonawca?.Login ?? "(brak)";
            TxtElKomponent.Text = zk.Komponent;
            TxtElSla.Text = zk.Sla_Godziny.ToString(CultureInfo.InvariantCulture);
            TxtElMnoznik.Text = zk.Mnoznik_Pilnosci.ToString("0.0#", CultureInfo.InvariantCulture);
        }
        else if (el is Zadanie_Programistyczne zp)
        {
            CmbElTyp.SelectedItem = "Programistyczne";
            CmbElPriorytet.SelectedItem = zp.Priorytet.ToString();
            TxtElTermin.Text = zp.Termin_Realizacji.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtElSzacGodz.Text = zp.Szacowane_Godziny.ToString("0.0", CultureInfo.InvariantCulture);
            TxtElPrzepracGodz.Text = zp.Przepracowane_Godziny.ToString("0.0", CultureInfo.InvariantCulture);
            CmbElWykonawca.SelectedItem = zp.Wykonawca?.Login ?? "(brak)";
            TxtElKomponent.Text = zp.Komponent;
        }
        else if (el is Spotkanie_Projektowe sp)
        {
            CmbElTyp.SelectedItem = "Spotkanie";
            TxtElTermin.Text = sp.Termin_Realizacji.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtElCzasSpotkania.Text = sp.Czas_Trwania_Godz.ToString("0.0", CultureInfo.InvariantCulture);
            TxtElUczestnicy.Text = string.Join(", ", sp.Uczestnicy.Select(u => u.Login));
        }

        AktualizujWidocznoscPolTypu();
    }

    private (Element_Pracy Element, List<string> Uczestnicy) ZbudujElementZFormularza()
    {
        string id = (TxtElId.Text ?? "").Trim();
        string tytul = (TxtElTytul.Text ?? "").Trim();
        if (id.Length == 0 || tytul.Length == 0)
            throw new ArgumentException("Podaj ID oraz tytuł elementu.");

        string typ = CmbElTyp.SelectedItem as string ?? "Programistyczne";
        Status_Zadania status = Enum.Parse<Status_Zadania>(CmbElStatus.SelectedItem as string ?? "Nowe");
        DateTime termin = ParsujDate(TxtElTermin.Text ?? "");
        List<string> uczestnicy = new List<string>();

        if (typ == "Spotkanie")
        {
            decimal czas = ParsujDecimal(TxtElCzasSpotkania.Text ?? "1.0", "Czas trwania spotkania");
            if (czas <= 0M) throw new ArgumentException("Czas spotkania musi być większy od 0.");
            Spotkanie_Projektowe sp = new Spotkanie_Projektowe(id, tytul, status, termin, czas);
            uczestnicy = (TxtElUczestnicy.Text ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .ToList();
            foreach (string login in uczestnicy)
            {
                Czlonek_Zespolu? os = _menedzer.Znajdz_Czlonka(login);
                if (os != null) sp.Dodaj_Uczestnika(os);
            }
            return (sp, uczestnicy);
        }

        decimal szac = ParsujDecimal(TxtElSzacGodz.Text ?? "0", "Szacowane godziny");
        decimal przeprac = ParsujDecimal(TxtElPrzepracGodz.Text ?? "0", "Przepracowane godziny");
        if (szac < 0M || przeprac < 0M)
            throw new ArgumentException("Godziny nie mogą być ujemne.");

        string komponent = (TxtElKomponent.Text ?? "").Trim();
        if (komponent.Length == 0) komponent = "Rdzen";

        string? wykLogin = CmbElWykonawca.SelectedItem as string;
        Czlonek_Zespolu? wyk = !string.IsNullOrEmpty(wykLogin) && wykLogin != "(brak)"
            ? _menedzer.Znajdz_Czlonka(wykLogin)
            : null;

        if (typ == "Krytyczne")
        {
            if (!int.TryParse((TxtElSla.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int sla) || sla <= 0)
                throw new ArgumentException("SLA musi być dodatnią liczbą całkowitą.");
            decimal mnoznik = ParsujDecimal(TxtElMnoznik.Text ?? "1.5", "Mnożnik pilności");
            if (mnoznik < 1.0M)
                throw new ArgumentException("Mnożnik pilności musi wynosić co najmniej 1.0.");

            Zadanie_Krytyczne zk = new Zadanie_Krytyczne(id, tytul, status, szac, termin, komponent, sla, mnoznik);
            zk.Przepracowane_Godziny = przeprac;
            if (wyk != null) zk.Przypisz_Do(wyk);
            return (zk, uczestnicy);
        }

        Priorytet_Zadania priorytet = Enum.Parse<Priorytet_Zadania>(CmbElPriorytet.SelectedItem as string ?? "Sredni");
        Zadanie_Programistyczne zp = new Zadanie_Programistyczne(id, tytul, status, priorytet, szac, termin, komponent);
        zp.Przepracowane_Godziny = przeprac;
        if (wyk != null) zp.Przypisz_Do(wyk);
        return (zp, uczestnicy);
    }

    private void OnElDodajClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_wybranyProjektKod == null)
                throw new InvalidOperationException("Najpierw utwórz lub wybierz projekt.");

            (Element_Pracy el, List<string> ucz) = ZbudujElementZFormularza();
            _db.DodajElement(_wybranyProjektKod, el, ucz);
            OdswiezWszystko();
            UstawStatus($"Dodano element {el.Id} do SQLite.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnElZapiszClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_wybranyProjektKod == null)
                throw new InvalidOperationException("Wybierz projekt.");

            (Element_Pracy el, List<string> ucz) = ZbudujElementZFormularza();
            _db.AktualizujElement(_wybranyProjektKod, el, ucz);
            OdswiezWszystko();
            UstawStatus($"Zapisano zmiany dla elementu {el.Id}.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnElUsunClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            string id = (TxtElId.Text ?? "").Trim();
            if (id.Length == 0)
                throw new ArgumentException("Wybierz element z listy do usunięcia.");

            _db.UsunElement(id);
            OdswiezWszystko();
            OnElWyczyscClick(null, new RoutedEventArgs());
            UstawStatus($"Usunięto element {id} z SQLite.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnElLog1hClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            int idx = LbElementy.SelectedIndex;
            if (idx < 0 || idx >= _biezaceElementy.Count || _wybranyProjektKod == null)
                throw new ArgumentException("Wybierz zadanie z listy, aby zalogować czas.");

            if (_biezaceElementy[idx] is not Zadanie_Bazowe zad)
                throw new ArgumentException("Spotkanie nie posiada rejestru przepracowanych godzin.");

            zad.Zaloguj_Czas();
            _db.AktualizujElement(_wybranyProjektKod, zad);
            string id = zad.Id;
            decimal nowyCzas = zad.Przepracowane_Godziny;
            OdswiezWszystko();
            UstawStatus($"Zalogowano +1.0 h dla {id} (łącznie: {nowyCzas:0.0} h).", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnElWyczyscClick(object? sender, RoutedEventArgs e)
    {
        LbElementy.SelectedIndex = -1;
        TxtElId.Text = string.Empty;
        TxtElTytul.Text = string.Empty;
        CmbElStatus.SelectedItem = Status_Zadania.Nowe.ToString();
        CmbElPriorytet.SelectedItem = Priorytet_Zadania.Sredni.ToString();
        TxtElSzacGodz.Text = "8.0";
        TxtElPrzepracGodz.Text = "0.0";
        TxtElTermin.Text = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        CmbElWykonawca.SelectedItem = "(brak)";
        TxtElKomponent.Text = "Backend";
        TxtElSla.Text = "4";
        TxtElMnoznik.Text = "1.5";
        TxtElCzasSpotkania.Text = "1.0";
        TxtElUczestnicy.Text = string.Join(", ", _czlonkowie.Select(c => c.Login));
    }

    // --- Zdarzenia: Zespol ---
    private void OnCzSelected(object? sender, SelectionChangedEventArgs e)
    {
        int idx = LbZespol.SelectedIndex;
        if (idx < 0 || idx >= _czlonkowie.Count) return;

        Czlonek_Zespolu cz = _czlonkowie[idx];
        TxtCzLogin.Text = cz.Login;
        TxtCzImie.Text = cz.Imie;
        TxtCzNazwisko.Text = cz.Nazwisko;
        CmbCzRola.SelectedItem = cz.Rola.ToString();
        TxtCzStawka.Text = cz.Stawka_Godzinowa.ToString("0.00", CultureInfo.InvariantCulture);
    }

    private Czlonek_Zespolu ZbudujCzlonkaZFormularza()
    {
        string login = (TxtCzLogin.Text ?? "").Trim();
        string imie = (TxtCzImie.Text ?? "").Trim();
        string nazwisko = (TxtCzNazwisko.Text ?? "").Trim();
        if (login.Length == 0 || imie.Length == 0 || nazwisko.Length == 0)
            throw new ArgumentException("Uzupełnij login, imię oraz nazwisko.");

        decimal stawka = ParsujDecimal(TxtCzStawka.Text ?? "0", "Stawka godzinowa");
        if (stawka < 0M)
            throw new ArgumentException("Stawka godzinowa nie może być ujemna (hermetyzacja danych).");

        Rola_Czlonka rola = Enum.Parse<Rola_Czlonka>(CmbCzRola.SelectedItem as string ?? "Developer");
        return new Czlonek_Zespolu(imie, nazwisko, login, rola, stawka);
    }

    private void OnCzDodajClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            Czlonek_Zespolu cz = ZbudujCzlonkaZFormularza();
            _db.DodajCzlonka(cz);
            OdswiezWszystko();
            UstawStatus($"Dodano członka zespołu {cz.Login} ({cz.Pelne_Imie}).", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnCzZapiszClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            Czlonek_Zespolu cz = ZbudujCzlonkaZFormularza();
            _db.AktualizujCzlonka(cz);
            OdswiezWszystko();
            UstawStatus($"Zapisano zmiany dla {cz.Login}.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnCzUsunClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            string login = (TxtCzLogin.Text ?? "").Trim();
            if (login.Length == 0)
                throw new ArgumentException("Wybierz członka zespołu do usunięcia.");

            _db.UsunCzlonka(login);
            OdswiezWszystko();
            OnCzWyczyscClick(null, new RoutedEventArgs());
            UstawStatus($"Usunięto członka zespołu {login}.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnCzWyczyscClick(object? sender, RoutedEventArgs e)
    {
        LbZespol.SelectedIndex = -1;
        TxtCzLogin.Text = string.Empty;
        TxtCzImie.Text = string.Empty;
        TxtCzNazwisko.Text = string.Empty;
        CmbCzRola.SelectedIndex = 0;
        TxtCzStawka.Text = "100.00";
    }

    // --- Zdarzenia: Komentarze i Tagi ---
    private void OnKomFiltrChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isRefreshing) return;
        _wybranyKomentarzId = null;
        OdswiezListeKomentarzy();
    }

    private void OnKomSelected(object? sender, SelectionChangedEventArgs e)
    {
        int idx = LbKomentarze.SelectedIndex;
        if (idx < 0 || idx >= _biezaceKomentarze.Count) return;

        KomentarzRekord k = _biezaceKomentarze[idx];
        _wybranyKomentarzId = k.Id;
        TxtKomTresc.Text = k.Tresc;
    }

    private void OnKomDodajClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            string? elementId = CmbKomFiltr.SelectedItem as string;
            if (string.IsNullOrEmpty(elementId) || elementId == "Wszystkie")
                throw new ArgumentException("Wybierz konkretny element (np. ZAD-01) z listy Element.");
            string tresc = (TxtKomTresc.Text ?? "").Trim();
            if (tresc.Length == 0)
                throw new ArgumentException("Wpisz treść komentarza.");

            _db.DodajKomentarz(elementId, tresc);
            TxtKomTresc.Text = string.Empty;
            OdswiezListeKomentarzy();
            UstawStatus($"Dodano komentarz do {elementId}.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnKomZapiszClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_wybranyKomentarzId == null)
                throw new ArgumentException("Wybierz komentarz z listy do edycji.");
            string tresc = (TxtKomTresc.Text ?? "").Trim();
            if (tresc.Length == 0)
                throw new ArgumentException("Treść komentarza nie może być pusta.");

            _db.AktualizujKomentarz(_wybranyKomentarzId.Value, tresc);
            OdswiezListeKomentarzy();
            UstawStatus($"Zaktualizowano komentarz #{_wybranyKomentarzId.Value}.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnKomUsunClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_wybranyKomentarzId == null)
                throw new ArgumentException("Wybierz komentarz z listy do usunięcia.");

            int id = _wybranyKomentarzId.Value;
            _db.UsunKomentarz(id);
            _wybranyKomentarzId = null;
            TxtKomTresc.Text = string.Empty;
            OdswiezListeKomentarzy();
            UstawStatus($"Usunięto komentarz #{id}.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnTagDodajClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            string tag = (TxtTagNowy.Text ?? "").Trim();
            if (tag.Length == 0)
                throw new ArgumentException("Wpisz nazwę tagu.");

            _db.DodajTag(tag);
            TxtTagNowy.Text = string.Empty;
            OdswiezListeTagow();
            UstawStatus($"Dodano tag #{tag.ToLowerInvariant()}.", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    private void OnTagUsunClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            int idx = LbTagi.SelectedIndex;
            if (idx < 0 || idx >= _biezaceTagi.Count)
                throw new ArgumentException("Wybierz tag z listy do usunięcia.");

            TagRekord t = _biezaceTagi[idx];
            _db.UsunTag(t.Id);
            OdswiezListeTagow();
            UstawStatus($"Usunięto tag #{t.Nazwa} (ID {t.Id}).", false);
        }
        catch (Exception ex) { UstawStatus(ex.Message, true); }
    }

    // --- Zdarzenia: Testy i raport ---
    private void OnUruchomTestyClick(object? sender, RoutedEventArgs e)
    {
        TxtKonsolaWynik.Text = UruchomScenariuszeTestowe();
        UstawStatus("Wykonano scenariusze testowe TC-01–TC-08.", false);
    }

    private void OnGenerujRaportClick(object? sender, RoutedEventArgs e)
    {
        TxtKonsolaWynik.Text = UruchomRaportZBazyTekst();
        UstawStatus("Wygenerowano raport na podstawie aktualnych danych SQLite.", false);
    }

    private void OnStatystykiClick(object? sender, RoutedEventArgs e)
    {
        TextWriter original = Console.Out;
        using StringWriter sw = new StringWriter();
        try
        {
            Console.SetOut(sw);
            Projekt? proj = _wybranyProjektKod != null ? _menedzer[_wybranyProjektKod] : null;
            if (proj == null)
            {
                Console.WriteLine("Brak aktywnego projektu.");
            }
            else
            {
                Console.WriteLine($"=== STATYSTYKI CZASU: {proj.Kod} - {proj.Nazwa} ===");
                proj.Wyswietl_Statystyki_Czasu();
                Console.WriteLine($"Szacowany budzet projektu: {proj.Oblicz_Calkowity_Koszt():0.00} zl");
            }
        }
        finally
        {
            Console.SetOut(original);
        }
        TxtKonsolaWynik.Text = sw.ToString();
        UstawStatus("Obliczono statystyki czasu pracy.", false);
    }

    private string UruchomRaportZBazyTekst()
    {
        TextWriter original = Console.Out;
        using StringWriter sw = new StringWriter();
        try
        {
            Console.SetOut(sw);
            Console.WriteLine("=== RAPORT Z BAZY DANYCH SQLITE ===");
            Console.WriteLine($"Plik bazy: {_db.DbPath}");
            Console.WriteLine($"Data raportu: {DateTime.Today:yyyy-MM-dd}\n");

            Console.WriteLine("--- Projekty (Menedzer_Projektow.Wyswietl_Raport_Projektow) ---");
            _menedzer.Wyswietl_Raport_Projektow();

            Console.WriteLine("\n--- Elementy pracy (polimorfizm Generuj_Wiersz_Raportu) ---");
            foreach (Projekt p in _projekty)
            {
                Console.WriteLine($"\n[{p.Kod}] {p.Nazwa}:");
                foreach (Element_Pracy el in p.Pobierz_Wszystkie())
                    Console.WriteLine($"  {el.Generuj_Wiersz_Raportu()}");
                p.Wyswietl_Statystyki_Czasu();
            }

            Console.WriteLine("\n--- Rejestr komentarzy ---");
            Rejestr_Komentarzy rej = new Rejestr_Komentarzy();
            foreach (KomentarzRekord k in _db.PobierzKomentarze())
                rej.Dodaj_Komentarz(k.ElementId, $"({k.DataDodania}) {k.Tresc}");
            rej.Wyswietl_Wszystkie();

            Console.WriteLine("\n--- Analiza tagow ---");
            Analizator_Tagow an = new Analizator_Tagow(_db.PobierzTagi().Select(t => t.Nazwa));
            an.Przelicz_Wystapienia();
            an.Wyswietl_Wyniki();
        }
        finally
        {
            Console.SetOut(original);
        }
        return sw.ToString();
    }

    private static string UruchomScenariuszeTestowe()
    {
        TextWriter original = Console.Out;
        using StringWriter sw = new StringWriter();
        try
        {
            Console.SetOut(sw);
            DateTime dataOdniesienia = new DateTime(2026, 12, 21);
            Console.WriteLine("=== TESTY DETERMINISTYCZNE TC-01..TC-08 ===");
            Console.WriteLine($"Data odniesienia: {dataOdniesienia:yyyy-MM-dd}");

            Menedzer_Projektow menedzer = new Menedzer_Projektow();

            Console.WriteLine("\n--- TC-01: Zespol i walidacja stawek ---");
            Czlonek_Zespolu anna = new Czlonek_Zespolu("Anna", "Kowalska", "akowalska", Rola_Czlonka.Lider, 140.00M);
            Czlonek_Zespolu dmytro = new Czlonek_Zespolu("Dmytro", "Poleshchuk", "dpoleshchuk", Rola_Czlonka.Developer, 120.00M);
            Czlonek_Zespolu marek = new Czlonek_Zespolu("Marek", "Nowak", "mnowak", Rola_Czlonka.Tester, 90.00M);
            dmytro.Stawka_Godzinowa = -50.00M;
            menedzer.Dodaj_Czlonka(anna);
            menedzer.Dodaj_Czlonka(dmytro);
            menedzer.Dodaj_Czlonka(marek);
            anna.Wyswietl_Informacje();
            dmytro.Wyswietl_Informacje();
            marek.Wyswietl_Informacje();

            Console.WriteLine("\n--- TC-02: Projekt, lancuch konstruktorow i polimorfizm ---");
            Projekt p = new Projekt("PRJ-01", "Portal Zespolu v2");
            menedzer.Dodaj_Projekt(p);
            Zadanie_Programistyczne z1 = new Zadanie_Programistyczne("ZAD-01", "Autoryzacja JWT", Status_Zadania.W_Toku, Priorytet_Zadania.Wysoki, 12.0M, new DateTime(2026, 12, 18), "Backend");
            z1.Przypisz_Do(dmytro); z1.Zaloguj_Czas(8.5M, "Implementacja tokenow");
            Zadanie_Programistyczne z2 = new Zadanie_Programistyczne("ZAD-02", "Widok tablicy Kanban", Status_Zadania.Nowe, "sredni", 10.0M, new DateTime(2026, 12, 28), "Frontend");
            z2.Przypisz_Do(anna); z2.Zaloguj_Czas(2.0M, "Makiety UI");
            Zadanie_Krytyczne z3 = new Zadanie_Krytyczne("ZAD-03", "Blad wycieku pamieci API", Status_Zadania.W_Toku, 6.0M, new DateTime(2026, 12, 20), "Backend", 4, 1.5M);
            z3.Przypisz_Do(dmytro); z3.Zaloguj_Czas();
            Zadanie_Programistyczne z4 = new Zadanie_Programistyczne("ZAD-04", "Testy regresji") { Status = Status_Zadania.Zakonczone };
            z4.Przypisz_Do(marek); z4.Zaloguj_Czas(4.0M, "Zestaw testow zakonczony");
            Zadanie_Programistyczne z5 = new Zadanie_Programistyczne("ZAD-05", "Stary eksport XML", Status_Zadania.Anulowane, "nieznany", 5.0M, new DateTime(2026, 12, 15), "Integracje");
            z5.Przypisz_Do(marek); z5.Zaloguj_Czas(0.5M);
            Spotkanie_Projektowe s1 = new Spotkanie_Projektowe("SPT-01", "Przeglad sprintu", Status_Zadania.Nowe, new DateTime(2026, 12, 22), 1.5M);
            s1.Dodaj_Uczestnika(anna); s1.Dodaj_Uczestnika(dmytro); s1.Dodaj_Uczestnika(marek);
            p.Dodaj_Element(z1); p.Dodaj_Element(z2); p.Dodaj_Element(z3); p.Dodaj_Element(z4); p.Dodaj_Element(z5); p.Dodaj_Element(s1);
            foreach (Element_Pracy el in p.Pobierz_Wszystkie()) Console.WriteLine(el.Generuj_Wiersz_Raportu());

            Console.WriteLine("\n--- TC-03: Indeksery ---");
            Console.WriteLine($"Element [0]: {p[0]?.Id} - {p[0]?.Tytul}");
            Console.WriteLine($"Projekt['PRJ-01']: {menedzer["PRJ-01"]?.Nazwa}");
            Console.WriteLine($"Projekt['BRAK']: {(menedzer["BRAK"] == null ? "null" : menedzer["BRAK"]?.Nazwa)}");

            Console.WriteLine("\n--- TC-04: Zadania po terminie (I_Terminowy) ---");
            foreach (Element_Pracy el in p.Pobierz_Po_Terminie(dataOdniesienia))
            {
                int dni = Math.Abs(((I_Terminowy)el).Dni_Do_Terminu(dataOdniesienia));
                Console.WriteLine($"  ! {el.Id} ({el.Tytul}) - opoznienie: {dni} {(dni == 1 ? "dzien" : "dni")}");
            }

            Console.WriteLine("\n--- TC-05: Bezpieczne usuwanie anulowanych ---");
            int usuniete = p.Usun_Anulowane();
            Console.WriteLine($"Usunieto: {usuniete} | Pozostalo: {p.Liczba_Elementow}");

            Console.WriteLine("\n--- TC-06: Statystyki czasu pracy ---");
            p.Wyswietl_Statystyki_Czasu();

            Console.WriteLine("\n--- TC-07: Komentarze i tagi ---");
            Rejestr_Komentarzy kom = new Rejestr_Komentarzy();
            kom.Dodaj_Watek("ZAD-01", new List<string> { "Dodano obsluge refresh tokena." });
            kom.Dodaj_Komentarz("ZAD-01", "Wymagany code review.");
            kom.Dodaj_Komentarz("ZAD-03", "Priorytet maksymalny - analiza profilu pamieci.");
            kom.Wyswietl_Wszystkie();

            Analizator_Tagow an = new Analizator_Tagow(new[] { "backend", "api", "backend", "ui", "api", "backend", "testy" });
            an.Przelicz_Wystapienia();
            an.Wyswietl_Wyniki();

            Console.WriteLine("\n--- TC-08: Polimorfizm statyczny i raport koncowy ---");
            Raporter_Konsolowy.Licznik_Wyswietlen = 0;
            Raporter_Konsolowy rap = new Raporter_Konsolowy();
            rap.Wyswietl("Podsumowanie budzetu projektu PRJ-01");
            rap.Wyswietl(p.Liczba_Elementow);
            rap.Wyswietl(p.Oblicz_Calkowity_Koszt());
            rap.Wyswietl_Licznik();
            menedzer.Wyswietl_Raport_Projektow();
        }
        finally
        {
            Console.SetOut(original);
        }
        return sw.ToString();
    }

    private static decimal ParsujDecimal(string tekst, string nazwaPola)
    {
        string norm = tekst.Trim().Replace(',', '.');
        if (!decimal.TryParse(norm, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal wynik))
            throw new ArgumentException($"Nieprawidłowa liczba w polu '{nazwaPola}'.");
        return wynik;
    }

    private static DateTime ParsujDate(string tekst)
    {
        if (!DateTime.TryParseExact(tekst.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime data))
            throw new ArgumentException("Podaj datę w formacie RRRR-MM-DD (np. 2027-01-15).");
        return data;
    }
}
