using System;
using System.Collections.Generic;
using System.Globalization;

namespace MenedzerZadan
{
    internal class Program
    {
        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            DateTime data_odniesienia = new DateTime(2026, 12, 21);

            Console.WriteLine("=== MENEDZER ZADAN I PROJEKTOW DLA MALEGO ZESPOLU ===");
            Console.WriteLine($"Data odniesienia: {data_odniesienia:yyyy-MM-dd}");
            Element_Pracy.Podsumowanie_Globalne();

            Menedzer_Projektow menedzer = new Menedzer_Projektow();

            Console.WriteLine("\n--- TC-01: Zespol i walidacja stawek ---");
            Czlonek_Zespolu anna = new Czlonek_Zespolu("Anna", "Kowalska", "akowalska", Rola_Czlonka.Lider, 140.00M);
            Czlonek_Zespolu dmytro = new Czlonek_Zespolu("Dmytro", "Poleshchuk", "dpoleshchuk", Rola_Czlonka.Developer, 120.00M);
            Czlonek_Zespolu marek = new Czlonek_Zespolu("Marek", "Nowak", "mnowak", Rola_Czlonka.Tester, 90.00M);
            dmytro.Stawka_Godzinowa = -50.00M; // proba ustawienia ujemnej stawki

            menedzer.Dodaj_Czlonka(anna);
            menedzer.Dodaj_Czlonka(dmytro);
            menedzer.Dodaj_Czlonka(marek);
            anna.Wyswietl_Informacje();
            dmytro.Wyswietl_Informacje();
            marek.Wyswietl_Informacje();

            Console.WriteLine("\n--- TC-02: Projekt, lancuch konstruktorow i polimorfizm ---");
            Projekt p_crm = new Projekt("PRJ-01", "Portal Zespolu v2");
            menedzer.Dodaj_Projekt(p_crm);

            Zadanie_Programistyczne z1 = new Zadanie_Programistyczne(
                "ZAD-01", "Autoryzacja JWT", Status_Zadania.W_Toku,
                Priorytet_Zadania.Wysoki, 12.0M, new DateTime(2026, 12, 18), "Backend"
            );
            z1.Przypisz_Do(dmytro);
            z1.Zaloguj_Czas(8.5M, "Implementacja tokenow");

            Zadanie_Programistyczne z2 = new Zadanie_Programistyczne(
                "ZAD-02", "Widok tablicy Kanban", Status_Zadania.Nowe,
                "sredni", 10.0M, new DateTime(2026, 12, 28), "Frontend"
            );
            z2.Przypisz_Do(anna);
            z2.Zaloguj_Czas(2.0M, "Makiety UI");

            Zadanie_Krytyczne z3 = new Zadanie_Krytyczne(
                "ZAD-03", "Blad wycieku pamieci API", Status_Zadania.W_Toku,
                6.0M, new DateTime(2026, 12, 20), "Backend", 4, 1.5M
            );
            z3.Przypisz_Do(dmytro);
            z3.Zaloguj_Czas(); // przeciazona metoda bez parametrow (+1.0 h)

            Zadanie_Programistyczne z4 = new Zadanie_Programistyczne("ZAD-04", "Testy regresji");
            z4.Status = Status_Zadania.Zakonczone;
            z4.Przypisz_Do(marek);
            z4.Zaloguj_Czas(4.0M, "Zestaw testow zakonczony");

            Zadanie_Programistyczne z5 = new Zadanie_Programistyczne(
                "ZAD-05", "Stary eksport XML", Status_Zadania.Anulowane,
                "nieznany", 5.0M, new DateTime(2026, 12, 15), "Integracje"
            );
            z5.Przypisz_Do(marek);
            z5.Zaloguj_Czas(0.5M);

            Spotkanie_Projektowe s1 = new Spotkanie_Projektowe(
                "SPT-01", "Przeglad sprintu", Status_Zadania.Nowe,
                new DateTime(2026, 12, 22), 1.5M
            );
            s1.Dodaj_Uczestnika(anna);
            s1.Dodaj_Uczestnika(dmytro);
            s1.Dodaj_Uczestnika(marek);

            p_crm.Dodaj_Element(z1);
            p_crm.Dodaj_Element(z2);
            p_crm.Dodaj_Element(z3);
            p_crm.Dodaj_Element(z4);
            p_crm.Dodaj_Element(z5);
            p_crm.Dodaj_Element(s1);

            Element_Pracy.Podsumowanie_Globalne();
            foreach (Element_Pracy el in p_crm.Pobierz_Wszystkie())
            {
                Console.WriteLine(el.Generuj_Wiersz_Raportu());
            }

            Console.WriteLine("\n--- TC-03: Indeksery (liczbowy i tekstowy) ---");
            Console.WriteLine($"Element [0]: {p_crm[0]?.Id} - {p_crm[0]?.Tytul}");
            Console.WriteLine($"Element [99] (poza zakresem): {(p_crm[99] == null ? "null" : p_crm[99]?.Id)}");
            Console.WriteLine($"Projekt['PRJ-01']: {menedzer["PRJ-01"]?.Nazwa}");
            Console.WriteLine($"Projekt['BRAK']: {(menedzer["BRAK"] == null ? "null" : menedzer["BRAK"]?.Nazwa)}");

            Console.WriteLine("\n--- TC-04: Zadania po terminie (interfejs I_Terminowy) ---");
            List<Element_Pracy> zalegle = p_crm.Pobierz_Po_Terminie(data_odniesienia);
            Console.WriteLine($"Liczba elementow po terminie: {zalegle.Count}");
            foreach (Element_Pracy el in zalegle)
            {
                I_Terminowy term = (I_Terminowy)el;
                int dni_opoznienia = Math.Abs(term.Dni_Do_Terminu(data_odniesienia));
                string jedn = dni_opoznienia == 1 ? "dzien" : "dni";
                Console.WriteLine($"  ! {el.Id} ({el.Tytul}) - opoznienie: {dni_opoznienia} {jedn}");
            }

            Console.WriteLine("\n--- TC-05: Bezpieczne usuwanie anulowanych (petla for wstecz) ---");
            int usuniete = p_crm.Usun_Anulowane();
            Console.WriteLine($"Usunieto elementow anulowanych: {usuniete} | Pozostalo: {p_crm.Liczba_Elementow}");

            Console.WriteLine("\n--- TC-06: Statystyki czasu pracy i sortowanie ---");
            p_crm.Wyswietl_Statystyki_Czasu();

            Console.WriteLine("\n--- TC-07: Rejestr komentarzy i analiza tagow ---");
            Rejestr_Komentarzy komentarze = new Rejestr_Komentarzy();
            komentarze.Dodaj_Watek("ZAD-01", new List<string> { "Dodano obsluge refresh tokena." });
            komentarze.Dodaj_Komentarz("ZAD-01", "Wymagany code review.");
            komentarze.Dodaj_Komentarz("ZAD-03", "Priorytet maksymalny - analiza profilu pamieci.");
            komentarze.Wyswietl_Wszystkie();

            List<string> tagi = new List<string> { "backend", "api", "backend", "ui", "api", "backend", "testy" };
            Analizator_Tagow analizator = new Analizator_Tagow(tagi);
            analizator.Przelicz_Wystapienia();
            Console.WriteLine("Czestosc tagow:");
            analizator.Wyswietl_Wyniki();

            Console.WriteLine("\n--- TC-08: Polimorfizm statyczny i raport koncowy ---");
            Raporter_Konsolowy raporter = new Raporter_Konsolowy();
            raporter.Wyswietl("Podsumowanie budzetu projektu PRJ-01");
            raporter.Wyswietl(p_crm.Liczba_Elementow);
            raporter.Wyswietl(p_crm.Oblicz_Calkowity_Koszt());
            raporter.Wyswietl_Licznik();
            menedzer.Wyswietl_Raport_Projektow();
        }
    }
}
