# Smooth Recovery

Nadzór nad sesją, przywracanie Explorera i skrót awaryjny Ctrl+Alt+F11.

- `--resume` uruchamia skonfigurowaną sesję nad aktywnym pulpitem Explorera przy działającym pasku Smooth. Nie ponawia autostartu i nie zamyka okien użytkownika.

- `Program.cs` uruchamia menedżera sesji i obserwuje jego gotowość oraz zakończenie. Sygnał `SmoothShell.Reload` przeładowuje hosta i pulpit bez wylogowania. Tryb `--restore` przywraca Explorera.
- Wspólny `Kit/Session.cs` rozpoznaje własny wpis powłoki użytkownika i cofa go przy odzyskiwaniu. Moduł nie zmienia globalnego Winlogon.
- `WorkAreas.cs` obsługuje rezerwacje miejsca dla paska na monitorach bez Explorera i przywraca niezmienione obszary po zamknięciu. Nadzór odbiera cykliczne sygnały od menedżera sesji.
