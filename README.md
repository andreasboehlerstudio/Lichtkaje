<img src="docs/assets/lichtkaje.png" width="72" alt="Lichtkaje">

# Lichtkaje für Windows

[English guide](README.en.md) · [English website](https://andreasboehlerstudio.github.io/Lichtkaje/en.html)

**Sprache**  Auf einem deutschsprachigen Windows startet Lichtkaje auf Deutsch, sonst auf Englisch. Wähle unter **Einstellungen → Sprache** Deutsch, English oder die Windows-Sprache und starte Lichtkaje neu. Die Sprachwahl verändert weder die Dateien noch vorhandene Archivpfade.

Lichtkaje importiert Fotos, Videos und Live Photos vom iPhone über USB und prüft die Kopien auf dem PC. Für den Rückweg verwendet die App LocalSend im eigenen WLAN.

**Version 0.4.0** · Windows x64 · .NET 10 Desktop Runtime x64

**[Für Windows herunterladen (ZIP)](https://github.com/andreasboehlerstudio/Lichtkaje/releases/download/v0.4.0/Lichtkaje-0.4.0-Windows-x64.zip)** · [Versionshinweise und SHA-256](https://github.com/andreasboehlerstudio/Lichtkaje/releases/tag/v0.4.0)

[Website und interaktive Demo](https://andreasboehlerstudio.github.io/Lichtkaje/) · [Anleitung](https://andreasboehlerstudio.github.io/Lichtkaje/#anleitung) · [Häufige Fragen](https://andreasboehlerstudio.github.io/Lichtkaje/#faq)

Du kannst die Entwicklung von Lichtkaje über [GitHub Sponsors](https://github.com/sponsors/andreasboehlerstudio) unterstützen. Der Button „Buy me a coffee“ unter „Einstellungen“ in der Seitenleiste öffnet direkt das Profil von Andreas Böhler.

![Monatsansicht mit Beispieldateien](docs/assets/monate.png)

## Starten

Das Windows-Paket vollständig entpacken und `Lichtkaje.exe` öffnen. Die Ordner `Apple` und `Notices` sowie die DLLs gehören zur Anwendung. Wer den Quellcode verwendet, kann das Paket mit dem Befehl unter „Projekt und Tests“ selbst erstellen.

Beim Wechsel von Vela übernimmt Lichtkaje vorhandene Einstellungen und den bisherigen Zielordner, wenn noch keine eigenen Einstellungen vorliegen. Neue Installationen verwenden „Bilder“ → „Lichtkaje“. Frühere Archive und Protokolle bleiben an ihrem Speicherort.

## Mediathek

- **[Jahre](docs/assets/jahre.png)** zeigt pro Jahr eine Karte mit Vorschau, Anzahl und Größe. Ein Klick öffnet die Monate dieses Jahres.
- **[Monate](docs/assets/monate.png)** zeigt Monate mit Medien, beginnend mit dem neuesten. Ein Klick öffnet das Raster für den Monat. Über „Alle Zeiträume“ wird die zeitliche Einschränkung aufgehoben.
- **[Raster](docs/assets/raster.png)** und **[Liste](docs/assets/liste.png)** zeigen Einzelaufnahmen mit Dateidetails. Ein Klick öffnet die Details. Das Häkchen bestimmt die Auswahl für die Übertragung.
- Alle Ansichten teilen sich Suche, Medienfilter und Auswahl. Eine Karte mit Minuszeichen ist teilweise ausgewählt. Ihr Häkchen betrifft alle Treffer dieses Zeitraums. „Auswahl aufheben“ entfernt sämtliche Häkchen.
- **Nur einen Monat kopieren** geht nach Öffnen des Monats mit „Nur sichtbare auswählen“. Andernfalls bleiben zuvor markierte Medien außerhalb der Ansicht ausgewählt. Die App weist auf ausgeblendete Auswahlen hin und fragt vor der Übernahme nach.

Bei Windows-USB verwendet Lichtkaje das vom Gerät gemeldete Aufnahmedatum, sofern es vorliegt. Sonst zählt der Dateizeitstempel des Originals, bei einem Live Photo vorrangig der des Standbildes. Die Dateidetails nennen die verwendete Quelle. Das Datum wird in der Ortszeit des PCs angezeigt und kann vom Datum in Apple Fotos abweichen. Medien ohne Zeitstempel stehen unter „Ohne Datum“.

## Erster Import

1. Einen Zielordner außerhalb der Quelle auf einem Laufwerk mit ausreichend freiem Speicher wählen. 1 GB bleibt als Reserve eingeplant.
2. [Apple-Geräte für Windows](https://support.apple.com/de-de/120267) einrichten. Das iPhone mit einem USB-Datenkabel verbinden, entsperren und diesem PC vertrauen. Für die Windows-Übertragung auf dem iPhone „Originale behalten“ auswählen. Sind Originale nur in iCloud gespeichert, diese zunächst in voller Auflösung herunterladen.
3. „iPhone einlesen“ verwenden. Standardmäßig versucht Lichtkaje zuerst „Apple-Originale“. Steht dieser Zugang nicht bereit, versucht die Schaltfläche „Windows-USB“ und zeigt einen Hinweis. Die zwei Zugänge können links auch direkt aufgerufen werden. Ein Klick auf eine Quelle liest sie neu ein.
4. Zum ersten Test nur wenige Aufnahmen auswählen. Unter „Mediathek“ die Auswahl aufheben und die gewünschten Aufnahmen anhaken. Filter und Suche blenden Einträge aus. „Nur sichtbare auswählen“ beschränkt die Auswahl auf die Treffer. Vorher sind alle eingelesenen Aufnahmen ausgewählt.
5. „Kopieren“ verwenden. Unter „Ordner öffnen“ den Zielordner erneut einlesen und die Ergebnisse prüfen. Ein kleines Foto, eine bearbeitete Aufnahme, ein Live Photo und ein längeres Video sind sinnvolle erste Tests. Bei fehlenden HEIC- oder RAW-Codecs kann die Vorschau ausbleiben. Die Originaldaten werden nicht konvertiert.

## Was bleibt bei einer Bearbeitung erhalten?

Die unveränderte Aufnahme, die fertig berechnete Ansicht und die Bearbeitungsdaten sind verschiedene Dateien. Welche verfügbar sind, hängt von iOS, dem USB-Zugang, dem Gerät und iCloud ab. Lichtkaje sucht nach zugänglichen Dateien. Die Anwendung kann die Vollständigkeit der Apple-Fotomediathek nicht anhand der sichtbaren Dateien beweisen.

| Anzeige | Bedeutung |
| --- | --- |
| Original | Datei, die die USB-Quelle als Ausgangsaufnahme bereitstellt, etwa IMG_0142.HEIC |
| Bearbeitet | Sichtbare Fassung mit angewandtem Zuschnitt, Licht oder Filter, etwa IMG_E0142.JPG |
| Bearbeitungsdaten | Beispielsweise eine AAE-Datei oder Daten aus dem Apple-Ordner Adjustments. Lichtkaje archiviert die Datei und berechnet daraus kein neues Bild. |
| Ohne Fassung | Änderungsdaten erkannt, passende fertige Fassung fehlt. Die Aufnahme auf dem iPhone behalten. |
| Live Photo | Originalbild und Original-MOV mit übereinstimmendem Basisnamen im selben Ordner. Begleitbilder eines bearbeiteten Videos zählen nicht als Originalbild. Bei umbenannten Dateien kann die Zuordnung unvollständig sein. |

In der Mediathek zwischen „Original“ und „Bearbeitet“ umschalten, wenn beide Bilddateien vorhanden sind. Für den direkten Vergleich wird die jeweilige Bilddatei bis 64 MiB mit Windows-Bilddecodern gelesen. Die Miniaturansicht in der Liste kann davon abweichen. Die Größenbegrenzung gilt ausschließlich für die Vorschau.

„Apple-Originale“ liest per Apple File Conduit verfügbare Dateien aus DCIM und durchsucht PhotoData/Mutations/DCIM nach FullSizeRender und weiteren Begleitdateien. Es werden außerdem erkennbare lokale Mediendateien aus den zugänglichen CPLAssets-Unterordnern erfasst. Dabei können auch ausgeblendete Aufnahmen, Reste früherer Versionen und Duplikate sichtbar werden. Vor dem Import die Auswahl prüfen. Dieser Modus ist schreibgeschützt.

„Windows-USB“ verwendet Windows Portable Devices. Windows kann eine andere Auswahl oder konvertierte Dateien zeigen. Eine fehlende AAE-Datei beweist nicht, dass die Aufnahme unbearbeitet ist. Alben, Favoriten, die Fotos-Datenbank und verstellbare Bearbeitungsregler werden nicht rekonstruiert. [Apple beschreibt das Teilen mit allen Fotodaten](https://support.apple.com/de-de/guide/iphone/iphf28f17237/ios).

## Prüfung und Verschieben

- Erst wird eine temporäre Datei geschrieben. Lichtkaje vergleicht den SHA-256-Wert des gelesenen Datenstroms mit der gespeicherten Datei. Erst dann erhält die Kopie ihren endgültigen Namen. Enthaltene Metadaten bleiben Bestandteil der Datei.
- Im Zielverzeichnis stehen unter `.lichtkaje` lokale JSONL-Protokolle. Diese enthalten unter anderem Dateinamen, Pfade, Größen und Prüfsummen. Eine fehlende Abschlusszeile bedeutet, dass der gesamte Auftrag nicht abgeschlossen wurde.
- Nach einer Unterbrechung denselben Auftrag erneut starten. Lichtkaje vergleicht die vorhandenen Dateien erneut. Identische Daten bleiben liegen. Bei abweichendem Inhalt landet die zusammengehörige Gruppe in einem eigenen Ordner unter „Lichtkaje-Versionen“. In älteren Archiven wird ein vorhandener Ordner „Vela-Versionen“ weiterverwendet. Abgebrochene Dateien werden von vorn gelesen.
- Nur bei „Windows-USB“ ist „Verschieben“ möglich, sofern Windows Schreibzugriff und eindeutige Dateikennungen liefert. Erkannte fehlende Fassungen sperren die Option. Der Treiber oder iOS kann das Entfernen verweigern.
- Vor der gesonderten Bestätigung eine unabhängige zweite Sicherung anlegen. Danach liest Lichtkaje die Auswahl erneut ein und prüft Daten auf beiden Seiten. Bei einer Abweichung stoppt das Entfernen. Das Löschen einzelner Dateien über USB ist nicht atomar. Bei einer Unterbrechung können einzelne Dateien bereits entfernt sein. In diesem Fall Gerät und Protokoll prüfen.
- **Bei aktivierten [iCloud-Fotos](https://support.apple.com/de-de/108782) wirkt sich das Löschen auf synchronisierte Geräte aus.** Wenn du einzelne Regler weiter ändern möchtest, die Aufnahme in Apple Fotos behalten.

## Zurück zum iPhone

![Die Ansicht „An iPhone senden“ in Lichtkaje](docs/assets/senden.png)

1. Öffne [LocalSend auf dem iPhone](https://apps.apple.com/de/app/localsend/id1661733229), erlaube den Zugriff auf das lokale Netzwerk und lass die App geöffnet. Der QR-Code in Lichtkaje führt direkt zum App Store. **Auf dem PC genügt Lichtkaje.** Beide Geräte müssen im selben lokalen Netzwerk sein.
2. Ziehe Dateien aus dem Explorer auf „An iPhone senden“ oder klicke auf „Dateien auswählen“. Weitere Dateien kannst du jederzeit vor dem Bestätigen hinzufügen. Alternativ kannst du in der Mediathek einen PC-Ordner öffnen und eine Auswahl mit „An iPhone senden“ übernehmen.
3. **Alle Dateien** berücksichtigt auch ausgewählte Originale, Videos und Begleitdateien. Für ein Live Photo wählst du beim Ablegen das Foto und die zugehörige MOV-Datei zusammen aus. **Sichtbare Fassung** bevorzugt die fertige Bearbeitung. Fehlt bei erkannten Änderungen die passende bearbeitete Datei, sperrt Lichtkaje diesen Versand. Gleichnamige Dateien aus verschiedenen Ordnern bitte getrennt senden.
4. Klicke auf **Im WLAN suchen** und vergleiche Name und Adresse mit der Anzeige auf deinem iPhone. Wähle dein Gerät aus. Falls es fehlt, gib unter **Manuell verbinden** die lokale IPv4-Adresse aus LocalSend ein und klicke auf „Prüfen“. Unter „IP-Adresse und PIN“ kannst du bei Bedarf die PIN eingeben.
5. Klicke auf **Senden**, prüfe die Auswahl und bestätige den Empfänger. Nimm die Anfrage von Lichtkaje auf dem iPhone an. Bei vollständigem Erfolg leert sich die Sendeliste. Die Originale auf dem PC bleiben erhalten.

LocalSend überträgt einzelne Dateien. Das erneute Zusammenfügen zu einem Live Photo oder einer bearbeitbaren Aufnahme durch Apple Fotos ist nicht zugesichert.

Lichtkaje unterstützt das [LocalSend-v2-Protokoll](https://github.com/localsend/protocol) über HTTPS am Standardport 53317 im privaten IPv4-Netz. Nur während der Suche nimmt Lichtkaje kurz Geräteregistrierungen über HTTPS und Meldungen über UDP entgegen. Die manuelle Verbindung funktioniert ohne Multicast. Die Übertragung prüft das zuvor ermittelte Gerätezertifikat. Die App speichert die PIN nicht in den Einstellungen oder im Verlauf.

## Website

GitHub Pages veröffentlicht die [Website](https://andreasboehlerstudio.github.io/Lichtkaje/) direkt aus [`docs/`](docs/) auf `main`. Die Startseite liegt in [`docs/index.html`](docs/index.html). Die README und die Website verwenden dieselben Bilder in [`docs/assets/`](docs/assets/).

## Projekt und Tests

Der Programmcode liegt unter `src`. [Notices/Projekte.md](Notices/Projekte.md) nennt die verwendeten Schnittstellen und Bibliotheken. `tools/BuildIcon.ps1` erzeugt die Windows-Symbole aus Vektorgrafiken. Die Screenshots unter `docs` zeigen die Anwendung mit Testdaten.

Mit installiertem .NET SDK 10 oder 11 auf einem Windows-PC aus dem Projektordner ausführen.

```powershell
dotnet run --project tests/Tests.csproj -c Release
dotnet run --project tests/Tests.csproj -c Release -- --ui
dotnet run --project tests/Tests.csproj -c Release -- --english
dotnet run --project tests/Tests.csproj -c Release -- --ui --english
dotnet run --project tests/Tests.csproj -c Release -- --detect
dotnet publish src/Lichtkaje.csproj -c Release --no-self-contained -o dist/Lichtkaje-0.4.0
```

Der UI-Test verwendet ausschließlich künstliche Testdaten. Die Geräteabfrage ermittelt die Anzahl erreichbarer Apple-USB-Geräte. Die lokalen Tests prüfen unter anderem die Dateigruppen, Ein- und Ausgabe, den Schutz vor abweichenden Inhalten, das Entfernen an einer simulierten Quelle und das LocalSend-Protokoll mit einem simulierten Empfänger. Einstellungen und die letzten 100 Vorgänge landen lokal unter `%LOCALAPPDATA%\Lichtkaje`.

Der Fenstertest prüft die Mediathek mit 2.423 Einträgen, den Wechsel der Ansichten und den Versanddialog mit simulierten Explorer-Ereignissen. Er prüft unter anderem die Übernahme aus der Mediathek, Live-Photo-Dateien, fehlende Bearbeitungen, doppelte Pfade und das Abbrechen der Bestätigung.

Für den optionalen Integrationstest mit der [offiziellen LocalSend-CLI](https://github.com/localsend/localsend/releases/tag/v1.19.1) auf demselben PC die CLI im Projektordner mit `--alias Lichtkaje-QA-Test --destination .build/ls-test/downloads` starten. Den Zielordner vorher anlegen. In einer zweiten Konsole `dotnet run --project tests/Tests.csproj -c Release -- --localsend-cli Lichtkaje-QA-Test` ausführen. Nur die angezeigte Anfrage mit dem generierten PNG und der Textdatei bestätigen. Der Test vergleicht beide empfangenen Dateien byteweise. Er setzt eine aktive private IPv4-Verbindung voraus.

Der frühere USB-Kopiertest mit einer Vorversion deckte Originale und bearbeitete Fassungen ab. Er belegt weder die Vollständigkeit des Imports noch eine Wiederherstellung der Apple-Bearbeitungsregler.

Der separate Testhelfer `tools/UsbCheck` liest über Apple-USB. Ohne Parameter prüft er nur die Erkennung und Lesbarkeit. `--scan` sucht passende Aufnahmegruppen. Nur der ausdrückliche Aufruf mit `--copy-camera` kopiert bis zu zwei bearbeitete Kameraaufnahmen mit Begleitdateien in einen neuen Ordner unter Bilder/Lichtkaje. `--check-archive ORDNER` prüft die lokale Zuordnung und Vorschau ohne USB-Zugriff.
