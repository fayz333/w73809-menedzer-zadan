using System;
using System.Collections.Generic;

namespace MenedzerZadan
{
    public class Menedzer_Projektow
    {
        private readonly Dictionary<string, Projekt> _projekty = new Dictionary<string, Projekt>();
        private readonly Dictionary<string, Czlonek_Zespolu> _zespol = new Dictionary<string, Czlonek_Zespolu>();

        public Projekt? this[string kod]
        {
            get
            {
                if (_projekty.TryGetValue(kod, out Projekt? projekt))
                    return projekt;
                return null;
            }
            set
            {
                if (value != null)
                {
                    if (_projekty.ContainsKey(kod))
                        _projekty[kod] = value;
                    else
                        _projekty.Add(kod, value);
                }
            }
        }

        public void Dodaj_Projekt(Projekt projekt)
        {
            if (!_projekty.ContainsKey(projekt.Kod))
                _projekty.Add(projekt.Kod, projekt);
        }

        public Projekt? Pobierz_Projekt(string kod)
        {
            if (_projekty.TryGetValue(kod, out Projekt? projekt))
                return projekt;
            return null;
        }

        public void Dodaj_Czlonka(Czlonek_Zespolu czlonek)
        {
            if (!_zespol.ContainsKey(czlonek.Login))
                _zespol.Add(czlonek.Login, czlonek);
        }

        public Czlonek_Zespolu? Znajdz_Czlonka(string login)
        {
            if (_zespol.TryGetValue(login, out Czlonek_Zespolu? czlonek))
                return czlonek;
            return null;
        }

        public void Wyswietl_Raport_Projektow()
        {
            foreach (KeyValuePair<string, Projekt> para in _projekty)
            {
                Console.WriteLine(
                    $"Projekt [{para.Key}] {para.Value.Nazwa} | Elementy: {para.Value.Liczba_Elementow} | Budzet szac.: {para.Value.Oblicz_Calkowity_Koszt():0.00} zl"
                );
            }
        }
    }
}
