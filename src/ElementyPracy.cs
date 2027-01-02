using System;
using System.Collections.Generic;

namespace MenedzerZadan
{
    public abstract class Element_Pracy : I_Raportowalny
    {
        private static int _licznik_elementow = 0;
        private readonly DateTime _data_utworzenia;
        private string _tytul = string.Empty;

        public string Id { get; init; }
        public Status_Zadania Status { get; set; }

        public string Tytul
        {
            get { return _tytul; }
            set
            {
                if (!string.IsNullOrWhiteSpace(value))
                    _tytul = value.Trim();
                else
                    Console.WriteLine($"[Ostrzezenie] Tytul elementu {Id} nie moze byc pusty.");
            }
        }

        public DateTime Data_Utworzenia
        {
            get { return _data_utworzenia; }
        }

        public static int Liczba_Utworzonych_Elementow
        {
            get { return _licznik_elementow; }
        }

        protected Element_Pracy(string id, string tytul, Status_Zadania status)
        {
            Id = id;
            Tytul = tytul;
            Status = status;
            _data_utworzenia = new DateTime(2026, 12, 1);
            _licznik_elementow++;
        }

        public static void Podsumowanie_Globalne()
        {
            Console.WriteLine($"Laczna liczba utworzonych elementow pracy: {_licznik_elementow}");
        }

        public abstract decimal Oblicz_Szacowany_Koszt();
        public abstract string Opis_Krotki();

        public virtual string Generuj_Wiersz_Raportu()
        {
            return $"{Id} | {Opis_Krotki()} | {Tytul} | Status: {Status} | Koszt: {Oblicz_Szacowany_Koszt():0.00} zl";
        }
    }

    public abstract class Zadanie_Bazowe : Element_Pracy, I_Przypisywalny, I_Terminowy
    {
        private decimal _szacowane_godziny;
        private decimal _przepracowane_godziny;

        public Priorytet_Zadania Priorytet { get; set; }
        public Czlonek_Zespolu? Wykonawca { get; protected set; }
        public DateTime Termin_Realizacji { get; set; }

        public decimal Szacowane_Godziny
        {
            get { return _szacowane_godziny; }
            set
            {
                if (value >= 0M)
                    _szacowane_godziny = value;
                else
                    Console.WriteLine($"[Ostrzezenie] Szacowane godziny dla {Id} musza byc >= 0.");
            }
        }

        public decimal Przepracowane_Godziny
        {
            get { return _przepracowane_godziny; }
            set
            {
                if (value >= 0M)
                    _przepracowane_godziny = value;
                else
                    Console.WriteLine($"[Ostrzezenie] Przepracowane godziny dla {Id} musza byc >= 0.");
            }
        }

        public decimal Pozostale_Godziny
        {
            get
            {
                decimal roznica = _szacowane_godziny - _przepracowane_godziny;
                return roznica > 0M ? roznica : 0M;
            }
        }

        protected Zadanie_Bazowe(
            string id,
            string tytul,
            Status_Zadania status,
            Priorytet_Zadania priorytet,
            decimal szacowane_godziny,
            DateTime termin_realizacji
        ) : base(id, tytul, status)
        {
            Priorytet = priorytet;
            _szacowane_godziny = 0M;
            _przepracowane_godziny = 0M;
            Szacowane_Godziny = szacowane_godziny;
            Termin_Realizacji = termin_realizacji;
        }

        public void Przypisz_Do(Czlonek_Zespolu osoba)
        {
            Wykonawca = osoba;
        }

        public bool Czy_Po_Terminie(DateTime data_odniesienia)
        {
            if (Status == Status_Zadania.Zakonczone || Status == Status_Zadania.Anulowane)
                return false;
            return data_odniesienia.Date > Termin_Realizacji.Date;
        }

        public int Dni_Do_Terminu(DateTime data_odniesienia)
        {
            return (Termin_Realizacji.Date - data_odniesienia.Date).Days;
        }

        public void Zaloguj_Czas()
        {
            Zaloguj_Czas(1.0M);
        }

        public void Zaloguj_Czas(decimal godziny)
        {
            if (godziny > 0M)
                _przepracowane_godziny += godziny;
            else
                Console.WriteLine($"[Ostrzezenie] Nie mozna zalogowac niedodatniego czasu ({godziny}) dla {Id}.");
        }

        public void Zaloguj_Czas(decimal godziny, string notatka)
        {
            if (godziny > 0M)
            {
                Zaloguj_Czas(godziny);
                Console.WriteLine($"  + Czas {Id}: +{godziny:0.0} h ({notatka})");
            }
            else
            {
                Console.WriteLine($"[Ostrzezenie] Nie mozna zalogowac niedodatniego czasu ({godziny}) dla {Id}.");
            }
        }

        public override decimal Oblicz_Szacowany_Koszt()
        {
            decimal stawka = Wykonawca != null ? Wykonawca.Stawka_Godzinowa : 100.00M;
            return _szacowane_godziny * stawka;
        }

        public abstract Priorytet_Zadania Priorytet_Efektywny();
    }

    public class Zadanie_Programistyczne : Zadanie_Bazowe
    {
        public string Komponent { get; set; }

        public Zadanie_Programistyczne(
            string id,
            string tytul,
            Status_Zadania status,
            Priorytet_Zadania priorytet,
            decimal szacowane_godziny,
            DateTime termin_realizacji,
            string komponent
        ) : base(id, tytul, status, priorytet, szacowane_godziny, termin_realizacji)
        {
            Komponent = komponent;
        }

        public Zadanie_Programistyczne(
            string id,
            string tytul,
            Status_Zadania status,
            string priorytet_tekst,
            decimal szacowane_godziny,
            DateTime termin_realizacji,
            string komponent
        ) : this(
            id,
            tytul,
            status,
            Parsuj_Priorytet(priorytet_tekst),
            szacowane_godziny,
            termin_realizacji,
            komponent
        )
        {
        }

        public Zadanie_Programistyczne(string id, string tytul)
            : this(id, tytul, Status_Zadania.Nowe, Priorytet_Zadania.Sredni, 4.0M, new DateTime(2026, 12, 31), "Rdzen")
        {
        }

        private static Priorytet_Zadania Parsuj_Priorytet(string tekst)
        {
            if (Enum.TryParse<Priorytet_Zadania>(tekst, true, out Priorytet_Zadania wynik))
                return wynik;
            Console.WriteLine($"[Ostrzezenie] Nieznany priorytet '{tekst}', ustawiono Sredni.");
            return Priorytet_Zadania.Sredni;
        }

        public override Priorytet_Zadania Priorytet_Efektywny()
        {
            return Priorytet;
        }

        public override string Opis_Krotki()
        {
            return $"Zadanie [{Komponent}] ({Priorytet_Efektywny()})";
        }
    }

    public class Zadanie_Krytyczne : Zadanie_Programistyczne
    {
        private decimal _mnoznik_pilnosci;

        public int Sla_Godziny { get; set; }

        public decimal Mnoznik_Pilnosci
        {
            get { return _mnoznik_pilnosci; }
            set
            {
                if (value >= 1.0M)
                    _mnoznik_pilnosci = value;
                else
                    Console.WriteLine($"[Ostrzezenie] Mnoznik pilnosci musi wynosic >= 1.0.");
            }
        }

        public Zadanie_Krytyczne(
            string id,
            string tytul,
            Status_Zadania status,
            decimal szacowane_godziny,
            DateTime termin_realizacji,
            string komponent,
            int sla_godziny,
            decimal mnoznik_pilnosci
        ) : base(id, tytul, status, Priorytet_Zadania.Krytyczny, szacowane_godziny, termin_realizacji, komponent)
        {
            Sla_Godziny = sla_godziny;
            _mnoznik_pilnosci = 1.5M;
            Mnoznik_Pilnosci = mnoznik_pilnosci;
        }

        public override decimal Oblicz_Szacowany_Koszt()
        {
            return base.Oblicz_Szacowany_Koszt() * _mnoznik_pilnosci;
        }

        public override Priorytet_Zadania Priorytet_Efektywny()
        {
            return Priorytet_Zadania.Krytyczny;
        }

        public override string Opis_Krotki()
        {
            return $"KRYTYCZNE [{Komponent}] (SLA {Sla_Godziny}h)";
        }
    }

    public class Spotkanie_Projektowe : Element_Pracy, I_Terminowy
    {
        private decimal _czas_trwania_godz;
        private readonly List<Czlonek_Zespolu> _uczestnicy = new List<Czlonek_Zespolu>();

        public DateTime Termin_Realizacji { get; set; }

        public decimal Czas_Trwania_Godz
        {
            get { return _czas_trwania_godz; }
            set
            {
                if (value > 0M)
                    _czas_trwania_godz = value;
            }
        }

        public IReadOnlyList<Czlonek_Zespolu> Uczestnicy
        {
            get { return _uczestnicy; }
        }

        public Spotkanie_Projektowe(
            string id,
            string tytul,
            Status_Zadania status,
            DateTime termin_realizacji,
            decimal czas_trwania_godz
        ) : base(id, tytul, status)
        {
            Termin_Realizacji = termin_realizacji;
            _czas_trwania_godz = 1.0M;
            Czas_Trwania_Godz = czas_trwania_godz;
        }

        public void Dodaj_Uczestnika(Czlonek_Zespolu osoba)
        {
            _uczestnicy.Add(osoba);
        }

        public bool Czy_Po_Terminie(DateTime data_odniesienia)
        {
            if (Status == Status_Zadania.Zakonczone || Status == Status_Zadania.Anulowane)
                return false;
            return data_odniesienia.Date > Termin_Realizacji.Date;
        }

        public int Dni_Do_Terminu(DateTime data_odniesienia)
        {
            return (Termin_Realizacji.Date - data_odniesienia.Date).Days;
        }

        public override decimal Oblicz_Szacowany_Koszt()
        {
            decimal suma = 0M;
            foreach (Czlonek_Zespolu osoba in _uczestnicy)
            {
                suma += osoba.Stawka_Godzinowa * _czas_trwania_godz;
            }
            return suma;
        }

        public override string Opis_Krotki()
        {
            return $"Spotkanie ({_uczestnicy.Count} os., {_czas_trwania_godz:0.0}h)";
        }
    }
}
