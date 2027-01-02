using System;

namespace MenedzerZadan
{
    public enum Status_Zadania
    {
        Nowe,
        W_Toku,
        Do_Weryfikacji,
        Zakonczone,
        Anulowane
    }

    public enum Priorytet_Zadania
    {
        Niski,
        Sredni,
        Wysoki,
        Krytyczny
    }

    public enum Rola_Czlonka
    {
        Developer,
        Tester,
        Lider,
        Projektant
    }
}
