using System;
using System.Collections.Generic;

namespace MenedzerZadan
{
    public class Rejestr_Komentarzy
    {
        private readonly Dictionary<string, List<string>> _komentarze = new Dictionary<string, List<string>>();

        public void Dodaj_Watek(string id_elementu, List<string> wpisy)
        {
            if (!_komentarze.ContainsKey(id_elementu))
                _komentarze.Add(id_elementu, new List<string>(wpisy));
        }

        public void Dodaj_Komentarz(string id_elementu, string tresc)
        {
            if (_komentarze.TryGetValue(id_elementu, out List<string>? lista))
            {
                lista.Add(tresc);
            }
            else
            {
                _komentarze.Add(id_elementu, new List<string> { tresc });
            }
        }

        public void Wyswietl_Wszystkie()
        {
            foreach (KeyValuePair<string, List<string>> para in _komentarze)
            {
                Console.WriteLine($"Watek {para.Key} ({para.Value.Count} wp.):");
                foreach (string wpis in para.Value)
                {
                    Console.WriteLine($"  - {wpis}");
                }
            }
        }
    }

    public class Analizator_Tagow
    {
        private readonly List<string> _tagi = new List<string>();
        private readonly Dictionary<string, int> _czestosc = new Dictionary<string, int>();

        public Analizator_Tagow(IEnumerable<string> tagi)
        {
            _tagi.AddRange(tagi);
        }

        public void Przelicz_Wystapienia()
        {
            _czestosc.Clear();
            foreach (string tag in _tagi)
            {
                string klucz = tag.ToLowerInvariant();
                if (_czestosc.ContainsKey(klucz))
                    _czestosc[klucz]++;
                else
                    _czestosc.Add(klucz, 1);
            }
        }

        public Dictionary<string, int> Pobierz_Wyniki()
        {
            return new Dictionary<string, int>(_czestosc);
        }

        public void Wyswietl_Wyniki()
        {
            foreach (KeyValuePair<string, int> para in _czestosc)
            {
                Console.WriteLine($"  #{para.Key}: {para.Value}");
            }
        }
    }

    public class Raporter_Konsolowy
    {
        public static int Licznik_Wyswietlen = 0;

        public void Wyswietl(string tekst)
        {
            Licznik_Wyswietlen++;
            Console.WriteLine($"[TXT] {tekst}");
        }

        public void Wyswietl(int liczba)
        {
            Licznik_Wyswietlen++;
            Console.WriteLine($"[INT] {liczba}");
        }

        public void Wyswietl(decimal kwota)
        {
            Licznik_Wyswietlen++;
            Console.WriteLine($"[PLN] {kwota:0.00} zl");
        }

        public void Wyswietl_Licznik()
        {
            Console.WriteLine($"Liczba wywolan metody Wyswietl(): {Licznik_Wyswietlen}");
        }
    }
}
