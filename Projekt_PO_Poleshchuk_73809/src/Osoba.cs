using System;

namespace MenedzerZadan
{
    public class Osoba
    {
        private string _imie = string.Empty;
        private string _nazwisko = string.Empty;

        public string Imie
        {
            get { return _imie; }
            protected set
            {
                if (!string.IsNullOrWhiteSpace(value))
                    _imie = value.Trim();
                else
                    _imie = "N/A";
            }
        }

        public string Nazwisko
        {
            get { return _nazwisko; }
            protected set
            {
                if (!string.IsNullOrWhiteSpace(value))
                    _nazwisko = value.Trim();
                else
                    _nazwisko = "N/A";
            }
        }

        public string Pelne_Imie
        {
            get { return $"{Imie} {Nazwisko}"; }
        }

        public Osoba(string imie, string nazwisko)
        {
            Imie = imie;
            Nazwisko = nazwisko;
        }

        public virtual void Wyswietl_Informacje()
        {
            Console.WriteLine($"Osoba: {Pelne_Imie}");
        }
    }

    public class Czlonek_Zespolu : Osoba
    {
        private decimal _stawka_godzinowa;

        public string Login { get; init; }
        public Rola_Czlonka Rola { get; set; }

        public decimal Stawka_Godzinowa
        {
            get { return _stawka_godzinowa; }
            set
            {
                if (value >= 0M)
                {
                    _stawka_godzinowa = value;
                }
                else
                {
                    Console.WriteLine(
                        $"[Ostrzezenie] Stawka nie moze byc ujemna dla {Login}. Zachowano: {_stawka_godzinowa:0.00} zl/h."
                    );
                }
            }
        }

        public Czlonek_Zespolu(
            string imie,
            string nazwisko,
            string login,
            Rola_Czlonka rola,
            decimal stawka_godzinowa
        ) : base(imie, nazwisko)
        {
            Login = login;
            Rola = rola;
            _stawka_godzinowa = 0M;
            Stawka_Godzinowa = stawka_godzinowa;
        }

        public override void Wyswietl_Informacje()
        {
            Console.WriteLine(
                $"[{Login}] {Pelne_Imie} | Rola: {Rola} | Stawka: {Stawka_Godzinowa:0.00} zl/h"
            );
        }
    }
}
