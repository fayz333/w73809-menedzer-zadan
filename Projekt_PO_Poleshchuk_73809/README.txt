PROJEKT Z PRZEDMIOTU PROGRAMOWANIE OBIEKTOWE
Temat: Menedżer zadań i projektów dla małego zespołu
Autor: Dmytro Poleshchuk (nr albumu: 73809)
Kierunek: Informatyka, Kolegium Informatyki Stosowanej, WSIiZ w Rzeszowie
Prowadzący: inż. Hubert Michna
Rok: 2026

Struktura katalogu:
- szablon.tex, style.tex, front.tex, wstep.tex, R1.tex, R2.tex, R3.tex, back.tex  -- dokumentacja LaTeX
- logoWSIiZ.png, figures/  -- logo uczelni, diagram klas UML, schemat statusów i wykresy
- src/                     -- kompletny projekt C# (.NET 8.0)

Uruchomienie aplikacji C#:
  cd src
  dotnet build
  dotnet run

Kompilacja dokumentacji LaTeX (pdfLaTeX, dwukrotnie):
  pdflatex szablon.tex
  pdflatex szablon.tex
