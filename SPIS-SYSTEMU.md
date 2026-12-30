# Smooth Recovery

Nadzór nad sesją, przywracanie Explorera i skrót awaryjny Ctrl+Alt+F11.

- `Program.cs` uruchamia menedżera sesji i obserwuje jego gotowość oraz zakończenie. Obsługuje tryb `--restore`.
- Wspólny `Kit/Session.cs` rozpoznaje własny wpis powłoki użytkownika i cofa go przy odzyskiwaniu. Moduł nie zmienia globalnego Winlogon.
