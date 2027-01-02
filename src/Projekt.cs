using System;
using System.Collections.Generic;

namespace MenedzerZadan
{
    public class Projekt
    {
        private readonly List<Element_Pracy> _elementy = new List<Element_Pracy>();

        public string Kod { get; init; }
        public string Nazwa { get; set; }

        public int Liczba_Elementow
        {
            get { return _elementy.Count; }
        }

        public Element_Pracy? this[int indeks]
        {
            get
            {
                if (indeks >= 0 && indeks < _elementy.Count)
                    return _elementy[indeks];
                return null;
            }
        }

        public Projekt(string kod, string nazwa)
        {
            Kod = kod;
            Nazwa = nazwa;
        }

        public void Dodaj_Element(Element_Pracy element)
        {
            _elementy.Add(element);
        }

        public List<Element_Pracy> Pobierz_Wszystkie()
        {
            return new List<Element_Pracy>(_elementy);
        }

        public List<I_Terminowy> Pobierz_Terminowe()
        {
            List<I_Terminowy> wynik = new List<I_Terminowy>();
            foreach (Element_Pracy el in _elementy)
            {
                if (el is I_Terminowy terminowy)
                    wynik.Add(terminowy);
            }
            return wynik;
        }

        public List<Element_Pracy> Pobierz_Po_Terminie(DateTime data_odniesienia)
        {
            List<Element_Pracy> zalegle = new List<Element_Pracy>();
            foreach (Element_Pracy el in _elementy)
            {
                if (el is I_Terminowy t && t.Czy_Po_Terminie(data_odniesienia))
                    zalegle.Add(el);
            }
            return zalegle;
        }

        public int Usun_Anulowane()
        {
            int usuniete = 0;
            // Iteracja wstecz (od Count - 1 do 0), aby bezpiecznie usuwac elementy metoda RemoveAt
            for (int i = _elementy.Count - 1; i >= 0; i--)
            {
                if (_elementy[i].Status == Status_Zadania.Anulowane)
                {
                    _elementy.RemoveAt(i);
                    usuniete++;
                }
            }
            return usuniete;
        }

        public decimal Oblicz_Calkowity_Koszt()
        {
            decimal suma = 0M;
            foreach (Element_Pracy el in _elementy)
            {
                suma += el.Oblicz_Szacowany_Koszt();
            }
            return suma;
        }

        public void Wyswietl_Statystyki_Czasu()
        {
            List<decimal> godziny = new List<decimal>();
            foreach (Element_Pracy el in _elementy)
            {
                if (el is Zadanie_Bazowe zb)
                    godziny.Add(zb.Przepracowane_Godziny);
            }

            if (godziny.Count == 0)
            {
                Console.WriteLine("Brak zadan do analizy czasu.");
                return;
            }

            decimal suma = 0M;
            decimal min = godziny[0];
            decimal max = godziny[0];
            foreach (decimal g in godziny)
            {
                suma += g;
                if (g < min) min = g;
                if (g > max) max = g;
            }

            decimal srednia = suma / godziny.Count;
            godziny.Sort();

            Console.WriteLine(
                $"Statystyki czasu ({godziny.Count} zad.): suma={suma:0.0} h, srednia={srednia:0.00} h, min={min:0.0} h, max={max:0.0} h"
            );
            Console.Write("Posortowane godziny rosnaco: ");
            for (int i = 0; i < godziny.Count; i++)
            {
                Console.Write(i < godziny.Count - 1 ? $"{godziny[i]:0.0}, " : $"{godziny[i]:0.0}");
            }
            Console.WriteLine();
        }
    }
}
