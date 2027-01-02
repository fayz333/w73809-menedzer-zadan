using System;

namespace MenedzerZadan
{
    public interface I_Przypisywalny
    {
        Czlonek_Zespolu? Wykonawca { get; }
        void Przypisz_Do(Czlonek_Zespolu osoba);
    }

    public interface I_Terminowy
    {
        DateTime Termin_Realizacji { get; }
        bool Czy_Po_Terminie(DateTime data_odniesienia);
        int Dni_Do_Terminu(DateTime data_odniesienia);
    }

    public interface I_Raportowalny
    {
        string Generuj_Wiersz_Raportu();
    }
}
