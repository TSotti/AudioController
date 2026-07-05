# AudioDeckStarter

Starter WPF in C# per un mixer audio in stile EarTrumpet, ma con filtro dei dispositivi.

## Funzioni incluse

- Mostra di base il dispositivo di uscita predefinito.
- In Impostazioni puoi scegliere quali altri dispositivi visualizzare.
- Slider volume per dispositivo.
- Slider volume per sessione/app audio.
- Cambio dell'uscita audio principale dall'app.
- Mirror verso più dispositivi tramite loopback capture + playback.
- Hotkey globale configurabile per aprire e portare in primo piano la finestra.
- Opzione "sempre in primo piano".
- Icona nella tray: doppio click per riaprire, menu per uscire.

## Requisiti

- Windows 10/11.
- Visual Studio 2022 con workload ".NET desktop development" oppure .NET SDK compatibile.
- NuGet ripristinerà automaticamente NAudio 2.3.0.

## Come avviare

```powershell
cd AudioDeckStarter
dotnet restore
dotnet run
```

Oppure apri `AudioDeckStarter.csproj` con Visual Studio e premi F5.

## Nota importante sul multi-output

Windows non espone un semplice switch nativo "manda l'audio di tutto il sistema a N uscite". In questo starter il multi-output è implementato come bridge:

1. cattura l'audio in loopback dal dispositivo principale;
2. lo riproduce sui dispositivi selezionati come mirror.

Questo può introdurre latenza e, su alcuni dispositivi, incompatibilità di formato. Per renderlo più robusto in produzione, aggiungi un resampler per ogni dispositivo di destinazione.

## Nota importante sul cambio uscita predefinita

`DefaultAudioDeviceSwitcher` usa un'interfaccia COM non documentata di Windows (`IPolicyConfig`), approccio comune nei tool audio desktop. Funziona su molte installazioni Windows, ma non è garantito da Microsoft come API pubblica.
