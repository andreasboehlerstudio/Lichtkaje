using System.Globalization;
namespace Lichtkaje;

// Resolve once, before WPF creates the first view. The language is fixed while
// jobs are running, including progress and removal confirmations on worker threads.
public static class UiText
{
    public static bool English { get; private set; }
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(English ? "en-US" : "de-DE");

    internal static string Resolve(string? preference, CultureInfo windows) => preference switch
    {
        "de" or "en" => preference,
        _ => windows.TwoLetterISOLanguageName == "de" ? "de" : "en"
    };

    internal static void Configure(string? preference)
    {
        English = Resolve(preference, CultureInfo.CurrentUICulture) == "en";
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.CurrentUICulture = Culture;
    }

    public static string LanguageTitle => English ? "Language" : "Sprache";
    public static string SystemDefault => English ? "Use Windows language" : "Windows-Sprache verwenden";
    public static string RestartHint => English ? "Restart Lichtkaje to apply the change." : "Die Änderung gilt nach einem Neustart von Lichtkaje.";

    public static string TogglePeriod => English ? "Select or clear every match in this period" : "Alle Treffer dieses Zeitraums an- oder abwählen";
    public static string PickForTransfer => English ? "Select for transfer" : "Für die Übertragung auswählen";
    public static string Minimize => English ? "Minimize" : "Minimieren";
    public static string Maximize => English ? "Maximize or restore" : "Maximieren oder wiederherstellen";
    public static string Close => English ? "Close" : "Schließen";
    public static string Settings => English ? "Settings" : "Einstellungen";
    public static string Support => English ? "Support Andreas Böhler on GitHub Sponsors" : "Andreas Böhler über GitHub Sponsors unterstützen";
    public static string SupportHint => English ? "Open GitHub Sponsors for Andreas Böhler in your browser" : "Öffnet GitHub Sponsors für Andreas Böhler im Browser";

    public static string Overview => English ? "Overview" : "Übersicht";
    public static string Library => English ? "Library" : "Mediathek";
    public static string SendToIPhone => English ? "Send to iPhone" : "An iPhone senden";
    public static string History => English ? "History" : "Verlauf";
    public static string Sources => English ? "SOURCES" : "QUELLEN";
    public static string AppleOriginals => English ? "Apple Originals" : "Apple-Originale";
    public static string AppleTip => English ? "Connect via Apple Devices over USB and look for edited versions" : "USB über Apple-Geräte mit Suche nach fertig bearbeiteten Bildern";
    public static string WindowsUsb => English ? "Windows USB" : "Windows-USB";
    public static string WindowsTip => English ? "Copy or move verified files using Windows Portable Devices" : "Kopieren oder geprüftes Verschieben über Windows Portable Devices";
    public static string OpenFolder => English ? "Open folder" : "Ordner öffnen";
    public static string Disconnected => English ? "No iPhone connected" : "Kein iPhone verbunden";
    public static string ScanIPhone => English ? "Scan iPhone" : "iPhone einlesen";

    public static string BeforeImport => English ? "Before importing" : "Vor dem Import";
    public static string OriginalsEdits => English ? "Originals and edits" : "Originale und Bearbeitungen";
    public static string AppleIntro => English ? "Apple mode also looks for edited versions. Choose “Keep Originals” on your iPhone to avoid conversion." : "Der Apple-Modus sucht auch nach fertigen Bearbeitungen. Wähle auf dem iPhone „Originale behalten“, um Umwandlungen zu vermeiden.";
    public static string Transfer => English ? "Transfer" : "Übertragung";
    public static string Photos => English ? "Photos" : "Fotos";
    public static string Other => English ? "Other" : "Weitere";
    public static string Change => English ? "Change" : "Ändern";
    public static string Destination => English ? "Destination" : "Zielordner";
    public static string Copy => English ? "Copy" : "Kopieren";
    public static string Move => English ? "Move" : "Verschieben";
    public static string KeepOriginals => English ? "Verify copies. Keep originals." : "Kopien prüfen. Originale behalten.";
    public static string SameWifi => English ? "Use LocalSend on the same Wi-Fi" : "Mit LocalSend im selben WLAN";
    public static string ChooseFiles => English ? "Choose files" : "Dateien wählen";
    public static string OpenDestination => English ? "Open destination in Explorer" : "Ziel im Explorer öffnen";

    public static string Years => English ? "Years" : "Jahre";
    public static string Months => English ? "Months" : "Monate";
    public static string Grid => English ? "Grid" : "Raster";
    public static string List => English ? "List" : "Liste";
    public static string SearchHint => English ? "Search by file or folder" : "Nach Datei oder Ordner suchen";
    public static string SearchLibrary => English ? "Search library" : "Mediathek durchsuchen";
    public static string Search => English ? "Search" : "Suchen";

    public static string All => English ? "All" : "Alle";
    public static string Edited => English ? "Edited" : "Bearbeitet";
    public static string NoRender => English ? "Missing edit" : "Ohne Fassung";
    public static string AllDates => English ? "All dates" : "Alle Zeiträume";
    public static string VisibleOnly => English ? "Select visible only" : "Nur sichtbare auswählen";
    public static string VisibleTip => English ? "Replace your entire selection with the current results" : "Ersetzt die gesamte Auswahl durch die aktuellen Treffer";
    public static string Deselect => English ? "Deselect all" : "Auswahl aufheben";
    public static string DeselectTip => English ? "Clear the selection, including any hidden items" : "Entfernt alle Häkchen, auch bei ausgeblendeten Medien";

    public static string ChooseSource => English ? "Choose source" : "Quelle wählen";
    public static string FileDetails => English ? "File details" : "Dateidetails";
    public static string CopyToPc => English ? "Copy to PC" : "Auf PC kopieren";
    public static string JournalHint => English ? "Each import creates a log with file names and SHA-256 checksums in the .lichtkaje folder at the destination." : "Für jeden Import liegt im Zielordner unter .lichtkaje ein Prüfprotokoll mit Dateinamen und SHA-256-Prüfsummen.";

    public static string PcArchive => English ? "Archive on this PC" : "Archiv auf dem PC";
    public static string ChangeDestination => English ? "Change destination" : "Zielordner ändern";
    public static string OpenExplorer => English ? "Open in Explorer" : "Im Explorer öffnen";

    public static string UsbMode => English ? "Default USB mode" : "USB-Modus beim Einlesen";
    public static string AppleInfo => English ? "Reads local originals and looks for saved edits. This mode requires Apple USB drivers and only supports copying." : "Liest lokale Originale und sucht zusätzlich nach gespeicherten Bearbeitungen. Dafür müssen die Apple-USB-Treiber installiert sein. Dieser Modus kopiert nur.";
    public static string WindowsInfo => English ? "Uses the files Windows can access on your iPhone. Moving requires driver support. Lichtkaje verifies the copies and asks before removing anything. With iCloud Photos on, deletions sync across devices." : "Verwendet die Dateien, die Windows vom iPhone erhält. Verschieben ist nur möglich, wenn der Treiber es zulässt. Lichtkaje prüft die Kopien und fragt vor dem Entfernen nach. Bei iCloud-Fotos betrifft das Löschen auch synchronisierte Geräte.";

    public static string EditsAndLive => English ? "Edits and Live Photos" : "Bearbeitungen und Live Photos";
    public static string PhoneSettings => English ? "On your iPhone, go to Settings → Apps → Photos → Transfer to Mac or PC and select “Keep Originals”. Download any iCloud-only originals first. USB can only back up files the phone makes available." : "Auf dem iPhone unter Einstellungen → Apps → Fotos → Auf Mac oder PC übertragen „Originale behalten“ auswählen. Nur in iCloud vorhandene Originale zuerst herunterladen. USB kann nur erreichbare Dateien sichern.";
    public static string EditsHint => English ? "The edited version includes changes such as cropping and filters. AAE files contain editing instructions. Lichtkaje does not apply them. Keep the photo in Apple Photos to adjust your edits later." : "Die sichtbare Fassung enthält beispielsweise Zuschnitt und Filter. AAE-Dateien speichern Änderungsdaten. Lichtkaje wendet diese nicht selbst an. Für nachträglich verstellbare Regler die Aufnahme in Apple Fotos behalten.";
    public static string VersionLine => English ? "Lichtkaje 0.4.0  ·  Windows x64  ·  USB and LocalSend v2" : "Lichtkaje 0.4.0  ·  Windows x64  ·  USB und LocalSend v2";
    public static string Cancel => English ? "Cancel" : "Abbrechen";

    public static string Connect => English ? "Connect your iPhone" : "iPhone verbinden";
    public static string ConnectTip => English ? "Connect via USB, unlock your iPhone and trust this PC." : "Per USB anschließen, entsperren und diesem PC vertrauen.";
    public static string Tips => English ? "Tips" : "Hinweise";
    public static string NoSource => English ? "No source scanned yet" : "Noch keine Quelle eingelesen";
    public static string OpenFile => English ? "Open file" : "Datei öffnen";

    public static string SendHelp => English ? "How to send files with LocalSend" : "Senden mit LocalSend erklärt";
    public static string HowTo => English ? "How it works" : "So geht’s";
    public static string OpenLocalSend => English ? "Open LocalSend on your iPhone" : "LocalSend auf dem iPhone öffnen";
    public static string LocalSendIntro => English ? "Leave the app open. Connect both devices to the same Wi-Fi." : "Lass die App geöffnet. PC und iPhone müssen im selben WLAN sein.";
    public static string PcOnly => English ? "All you need on your PC is Lichtkaje." : "Auf dem PC reicht Lichtkaje.";
    public static string InstallLocalSend => English ? "Install LocalSend" : "LocalSend installieren";
    public static string ScanWithPhone => English ? "Scan with your iPhone" : "Mit dem iPhone scannen";
    public static string AppStore => English ? "Go to App Store" : "Zum App Store";
    public static string OpenAppStore => English ? "Open LocalSend in the App Store" : "LocalSend im App Store öffnen";
    public static string QRCode => English ? "App Store QR code" : "QR-Code zum App Store";

    public static string ClearSelection => English ? "Clear selection" : "Auswahl leeren";
    public static string AddFiles => English ? "Add files" : "Dateien hinzufügen";
    public static string SelectInExplorer => English ? "Choose files in File Explorer" : "Dateien im Explorer auswählen";
    public static string SelectFiles => English ? "Select files" : "Dateien auswählen";
    public static string Type => English ? "Type" : "Art";
    public static string DropFiles => English ? "Drop photos and videos here" : "Fotos und Videos hierher ziehen";
    public static string DropHint => English ? "Live Photos and sidecar files welcome" : "Auch Live Photos und Begleitdateien";
    public static string AddMore => English ? "Drop or select more files" : "Weitere Dateien ablegen oder auswählen";
    public static string RemoveSelection => English ? "Remove from selection" : "Aus der Auswahl entfernen";
    public static string AllFiles => English ? "All files" : "Alle Dateien";
    public static string VisibleEdit => English ? "Edited version" : "Sichtbare Fassung";

    public static string SelectPhone => English ? "Choose iPhone" : "iPhone auswählen";
    public static string NoPhone => English ? "No iPhone selected" : "Noch kein iPhone ausgewählt";
    public static string MatchDevice => English ? "Choose the device name shown in LocalSend on your iPhone." : "Wähle das Gerät mit dem Namen, den LocalSend auf deinem iPhone anzeigt.";
    public static string FindWifi => English ? "Search Wi-Fi" : "Im WLAN suchen";
    public static string ManualConnect => English ? "Connect manually" : "Manuell verbinden";
    public static string LocalAddress => English ? "Local IP address from LocalSend" : "Lokale IP-Adresse aus LocalSend";
    public static string Check => English ? "Check" : "Prüfen";
    public static string Ip => English ? "IP address" : "IP-Adresse";
    public static string PinSetup => English ? "PIN, if set" : "PIN, falls eingerichtet";
    public static string OptionalPin => English ? "Optional LocalSend PIN" : "Optionale LocalSend-PIN";

    public static string ReviewFiles => English ? "Review files and recipient" : "Auswahl und Empfänger prüfen";
    public static string Send => English ? "Send" : "Senden";
    public static string AcceptOnPhone => English ? "Accept the transfer on your iPhone" : "Nach dem Senden auf dem iPhone annehmen";
    public static string PcOriginals => English ? "Originals stay on your PC." : "Die Originale bleiben auf dem PC.";
    public static string ReleaseToAdd => English ? "Drop to add" : "Zum Hinzufügen loslassen";
    public static string ReviewLater => English ? "Choose what to send after dropping your files." : "Du entscheidest anschließend, was gesendet wird.";
    public static string GotIt => English ? "Got it" : "Verstanden";

    public static string AppleConnection => English ? "iPhone  ·  USB / Apple Originals" : "iPhone  ·  USB / Apple-Originale";
    public static string NoAppleUsb => English ? "No Apple USB connection. Open Apple Devices for Windows, unlock your iPhone and trust this PC, or select Windows USB." : "Keine Apple-USB-Verbindung. Apple-Geräte für Windows öffnen, iPhone entsperren, diesem PC vertrauen oder den Windows-Modus wählen.";
    public static string OneDevice => English ? "Please connect just one Apple device via USB." : "Bitte nur ein Apple-Gerät per USB anschließen.";
    public static string DeviceUnavailable => English ? "Device unreachable" : "Gerät nicht erreichbar";
    public static string AccessDenied => English ? "No access. Unlock your iPhone and trust this PC" : "Kein Zugriff. Bitte iPhone entsperren und diesem PC vertrauen";
    public static string UnreadableFolder => English ? "Cannot read folder: " : "Ordner nicht lesbar: ";
    public static string UnavailableFile => English ? "File unavailable: " : "Datei nicht verfügbar: ";
    public static string OriginalsPrefix => English ? "Originals · " : "Originale · ";
    public static string EditsPrefix => English ? "Edits · " : "Bearbeitungen · ";
    public static string LocalCloudFiles => English ? "Local iCloud files · " : "Lokale iCloud-Dateien · ";
    public static string PhoneChanged => English ? "File changed on iPhone. Scan again." : "Datei auf dem iPhone geändert. Bitte neu einlesen.";
    public static string FileOpenFailed => English ? "Cannot open file" : "Datei kann nicht geöffnet werden";
    public static string UsbReadError => English ? "USB read error" : "USB-Lesefehler";

    public static string Undated => English ? "No date" : "Ohne Datum";
    public static string OneItem => English ? "1 item" : "1 Medium";
    public static string ItemsSuffix => English ? " items" : " Medien";
    public static string Unknown => English ? "unknown" : "unbekannt";

    public static string EditData => English ? "Edit data" : "Bearbeitungsdaten";
    public static string Sidecar => English ? "Sidecar file" : "Begleitdatei";
    public static string RenderedEdit => English ? "Edited version" : "Bearbeitete Fassung";
    public static string Movie => English ? "Movie" : "Film";
    public static string Image => English ? "Image" : "Bild";
    public static string Adjustments => English ? "Adjustments" : "Änderungsdaten";
    public static string DateFormat => English ? "MMM d, yyyy" : "dd.MM.yyyy";
    public static string Photo => English ? "Photo" : "Foto";
    public static string NoEditImage => English ? "Edit data without a matching edited file. Keep the original on your iPhone." : "Bearbeitungsdaten ohne passende sichtbare Fassung. Original auf dem iPhone behalten.";
    public static string BothVersions => English ? "Original and edited version available." : "Original und sichtbare Bearbeitung vorhanden.";
    public static string EditOnly => English ? "Edited version found. The original is missing." : "Bearbeitete Fassung erkannt. Das Original fehlt.";
    public static string OnlyAdjustments => English ? "Edit data found, but the edited file is missing. Keep the original on your iPhone." : "Bearbeitungsdaten gefunden, aber keine sichtbare Fassung. Original auf dem iPhone behalten.";
    public static string NoSeparateEdit => English ? "No separate edit found in this source." : "Keine separate Bearbeitung in dieser Quelle erkennbar.";
    public static string DateTaken => English ? "Date taken" : "Aufnahmedatum";
    public static string FileDate => English ? "File date" : "Dateidatum";
    public static string SelectionChanged => English ? "The selection has changed since the scan. Scan again before removing any files." : "Die Auswahl hat sich seit dem Einlesen geändert. Erneut einlesen, bevor etwas entfernt wird.";
    public static string ReadOnly => English ? "This source is read-only." : "Diese Quelle ist schreibgeschützt.";
    public static string PcFolder => English ? "  ·  PC folder" : "  ·  PC-Ordner";

    public static string NoMatches => English ? "No matching items" : "Keine passenden Medien";
    public static string ResetFilters => English ? "Reset all filters" : "Alle Filter zurücksetzen";
    public static string ReviewSelection => English ? "Review selection" : "Auswahl prüfen";

    public static string RequirePin => English ? "LocalSend requires the correct PIN." : "LocalSend benötigt die richtige PIN.";
    public static string EnterAddress => English ? "Enter the local IPv4 address shown in LocalSend, e.g. 192.168.1.23." : "Bitte die lokale IPv4-Adresse aus LocalSend eingeben, z. B. 192.168.1.23.";
    public static string InvalidPeer => English ? "Invalid device information. Open LocalSend and check the address." : "Ungültige Geräteinfo. Bitte LocalSend öffnen und Adresse prüfen.";
    public static string CertificateMismatch => English ? "The device ID does not match the certificate." : "Die Gerätekennung passt nicht zum Zertifikat.";
    public static string SelectSome => English ? "Please select files." : "Bitte Dateien auswählen.";
    public static string EmptyFile => English ? "A file is missing or empty." : "Eine Datei fehlt oder ist leer.";
    public static string SameName => English ? "Some files share a name. Send these folders separately." : "Mehrere Dateien heißen gleich. Bitte diese Ordner getrennt senden.";
    public static string AcceptTransfer => English ? "Accept on your iPhone …" : "Auf dem iPhone annehmen …";
    public static string NoFilesRequested => English ? "The recipient did not request any files." : "Das Ziel hat keine Dateien angefordert.";
    public static string Declined => English ? "Transfer declined." : "Empfang abgelehnt.";
    public static string BusyPeer => English ? "LocalSend is busy." : "LocalSend ist bereits beschäftigt.";
    public static string FileChanged => English ? "File changed: " : "Die Datei wurde geändert: ";
    public static string Sending => English ? "Sending · " : "Senden · ";
    public static string NoLocalConnection => English ? "No local IPv4 connection. Connect your PC to the same network as your iPhone." : "Keine lokale IPv4-Verbindung. Verbinde den PC mit dem Netzwerk des iPhones.";

    public static string Detected => English ? "iPhone detected  ·  USB" : "iPhone erkannt  ·  USB";
    public static string ReadyToScan => English ? "Ready to scan" : "Bereit zum Einlesen";
    public static string AllowAccess => English ? "Unlock your iPhone and allow access to photos and videos." : "Entsperre dein iPhone und erlaube den Zugriff auf Fotos und Videos.";
    public static string SaveFailed => English ? "Could not save your settings.\n" : "Einstellungen konnten nicht gespeichert werden.\n";
    public static string HistoryTimeFormat => English ? "MMM d, yyyy  ·  HH:mm" : "dd.MM.yyyy  ·  HH:mm";
    public static string CancelJob => English ? "Cancel this operation? Verified copies will stay in the archive." : "Vorgang abbrechen? Bereits geprüfte Kopien bleiben im Archiv.";
    public static string NoTransfers => English ? "No transfers yet" : "Noch keine Übertragungen";
    public static string HistoryTip => English ? "Your first import will appear here." : "Nach dem ersten Import erscheint hier das Ergebnis.";
    public static string UnknownSpace => English ? "Free space unknown" : "Speicherplatz unbekannt";
    public static string FreeSuffix => English ? " free" : " frei";
    public static string SelectArchive => English ? "Select the archive folder" : "Zielordner für das Archiv auswählen";
    public static string NewFolder => English ? "This folder will be created on your first import." : "Dieser Ordner wird beim ersten Import erstellt.";

    public static string Stopping => English ? "Stopping …" : "Vorgang wird beendet …";
    public static string Wait => English ? "Please wait …" : "Bitte warten …";
    public static string PeerTimeout => English ? "LocalSend did not respond in time." : "LocalSend hat nicht rechtzeitig geantwortet.";
    public static string Canceled => English ? "Canceled" : "Abgebrochen";
    public static string Timeout => English ? "Timed out" : "Zeitüberschreitung";
    public static string ExistingCopies => English ? "Completed copies are safe." : "Bereits abgeschlossene Kopien bleiben erhalten.";
    public static string Resume => English ? ". Completed copies are safe. You can restart a USB import with the same selection." : ". Bereits abgeschlossene Kopien bleiben erhalten. Bei einem USB-Import kannst du dieselbe Auswahl erneut starten.";
    public static string AppleMissing => English ? "Apple components unavailable. Try Windows USB or check Apple Devices for Windows.\n" : "Apple-Komponenten nicht verfügbar. Verwende Windows-USB oder prüfe Apple-Geräte für Windows.\n";
    public static string Stopped => English ? " · Stopped" : " · Angehalten";
    public static string VerifiedRemain => English ? "\n\nVerified files will be kept." : "\n\nBereits geprüfte Dateien bleiben erhalten.";
    public static string ReviewLog => English ? " Check your iPhone and the transfer log." : " Prüfe den aktuellen Stand auf dem iPhone und im Protokoll.";
    public static string Fallback => English ? "Apple Originals is unavailable. Lichtkaje switched to Windows USB. Only files visible to Windows are included. Check the Apple Devices app for additional edits." : "Apple-Originale ist nicht erreichbar. Lichtkaje hat Windows-USB verwendet. Die Auswahl enthält nur die Dateien, die Windows sehen kann. Für zusätzliche Bearbeitungen prüfe die App „Apple-Geräte“.";
    public static string ReadLocal => English ? "Scan local media folder" : "Lokalen Medienordner lesen";
    public static string ScanLibrary => English ? "Scan library" : "Mediathek einlesen";

    public static string NoMedia => English ? "No media available. Check that the iPhone is unlocked and the originals are stored locally." : "Keine erreichbaren Medien. Prüfe, ob das iPhone entsperrt ist und die Originale lokal vorliegen.";
    public static string Recent => English ? "Recent photos and videos" : "Zuletzt aufgenommen";
    public static string ShowAll => English ? "Show all" : "Alle anzeigen";
    public static string EditSelection => English ? "Edit selection" : "Auswahl ändern";
    public static string LoadingSuffix => English ? " is loading …" : " wird geladen …";
    public static string NoPreview => English ? "No preview · " : "Keine Vorschau · ";
    public static string OneSelected => English ? "1 item selected" : "1 Medium ausgewählt";
    public static string SelectedSuffix => English ? " items selected" : " Medien ausgewählt";

    public static string MoveToPc => English ? "Move to PC" : "Auf PC verschieben";
    public static string ConfirmAfterVerify => English ? "Verify first, then confirm removal." : "Erst prüfen, dann separat bestätigen.";
    public static string AppleCopyOnly => English ? "Copy only. Select Windows USB to move files." : "Nur kopieren. Zum Verschieben Windows-USB wählen.";
    public static string MoveLocked => English ? "Move unavailable. Check for missing edits or USB permissions." : "Verschieben gesperrt. Prüfe fehlende Fassungen oder USB-Rechte.";
    public static string CopyAndVerify => English ? "Copy to PC and verify" : "Auf den PC kopieren und prüfen";
    public static string ImportComplete => English ? "Import complete" : "Import abgeschlossen";
    public static string ConfirmRemoval => English ? "Remove originals from your iPhone?" : "Originale wirklich vom iPhone entfernen?";
    public static string RemoveAfterCheck => English ? "Removal after rechecking" : "Entfernen nach erneuter Prüfung";
    public static string MoveComplete => English ? "Move complete" : "Verschieben abgeschlossen";
    public static string UsbEnded => English ? "USB connection already closed. " : "USB-Verbindung bereits beendet. ";
    public static string UsbRemoved => English ? "\nThe selected USB files have been removed." : "\nDie ausgewählten USB-Dateien wurden entfernt.";

    public static string File => English ? "File" : "Datei";
    public static string Clear => English ? "Clear" : "Leeren";
    public static string LeaveOpen => English ? "Leave LocalSend open on your iPhone" : "LocalSend auf dem iPhone geöffnet lassen";
    public static string CheckName => English ? "Before sending, match the device name to the one in LocalSend." : "Prüfe vor dem Senden, ob der Gerätename mit der Anzeige in LocalSend übereinstimmt.";
    public static string StoreTitle => English ? "LocalSend on the App Store" : "LocalSend im App Store";
    public static string FindLocalSend => English ? "Open the App Store on your iPhone and search for LocalSend." : "Öffne den App Store auf dem iPhone und suche nach LocalSend.";
    public static string SendGuide => English ? "How to send with LocalSend" : "So sendest du mit LocalSend";
    public static string StepOne => English ? "1   Open LocalSend on your iPhone. Allow local network access and keep the app open. On the PC, you only need Lichtkaje.\n\n" : "1   Öffne LocalSend auf dem iPhone. Erlaube den Zugriff auf das lokale Netzwerk und bleib in der App. Am PC genügt Lichtkaje.\n\n";
    public static string StepTwo => English ? "2   Drag files from Explorer onto the drop area. For Live Photos, include both photo and video. Apple may not combine separate files into a Live Photo again.\n\n" : "2   Ziehe deine Dateien aus dem Explorer in die Sendefläche. Bei Live Photos Bild und Video zusammen auswählen. Apple setzt Einzeldateien eventuell nicht wieder zu einem Live Photo zusammen.\n\n";
    public static string StepThree => English ? "3   Search for your iPhone on the same Wi-Fi and check its name. Click “Send” and accept the transfer on your iPhone." : "3   Suche im selben WLAN nach dem iPhone und vergleiche den angezeigten Namen. Klicke auf „Senden“ und bestätige den Empfang auf dem iPhone.";
    public static string FileFilter => English ? "All files|*.*|Photos, videos and sidecar files|*.heic;*.heif;*.jpg;*.jpeg;*.png;*.mov;*.mp4;*.dng;*.aae;*.xmp;*.tiff;*.avif;*.gif;*.m4v" : "Alle Dateien|*.*|Fotos, Videos und Begleitdateien|*.heic;*.heif;*.jpg;*.jpeg;*.png;*.mov;*.mp4;*.dng;*.aae;*.xmp;*.tiff;*.avif;*.gif;*.m4v";
    public static string SkippedFiles => English ? "Folders, empty files and unreadable files were skipped. Drag individual files here from Explorer." : "Ordner sowie leere oder nicht lesbare Dateien wurden ausgelassen. Bitte ziehe einzelne Dateien aus dem Explorer hierher.";
    public static string AlreadySelected => English ? "Already selected" : "Schon ausgewählt";
    public static string Duplicates => English ? "These files are already in your selection." : "Diese Dateien stehen bereits in der Auswahl.";
    public static string EditMissing => English ? "Edited version missing. Choose “All files”." : "Bearbeitete Fassung fehlt. Wähle „Alle Dateien“.";
    public static string NoVisibleMedia => English ? "No photo or video selected. Choose “All files”." : "Kein Foto oder Video in der Auswahl. Wähle „Alle Dateien“.";
    public static string SendSeparately => English ? "Send files with the same name separately." : "Gleichnamige Dateien bitte getrennt senden.";
    public static string OneFile => English ? "1 file" : "1 Datei";
    public static string FilesSuffix => English ? " files" : " Dateien";
    public static string EditMode => English ? "Prefers edited photos and videos. Excludes sidecar files." : "Bevorzugt bearbeitete Fotos und Videos. Ohne Begleitdateien.";
    public static string OriginalMode => English ? "Includes selected originals, edits and sidecars." : "Mit ausgewählten Originalen, Bearbeitungen und Begleitdateien.";

    public static string ChangeDevice => English ? "Change device" : "Gerät wechseln";
    public static string AddressPin => English ? "IP address and PIN" : "IP-Adresse und PIN";
    public static string SearchLocalSend => English ? "Find LocalSend on Wi-Fi" : "LocalSend im WLAN suchen";
    public static string NoneFound => English ? "No device found" : "Kein Gerät gefunden";
    public static string DiscoveryHelp => English ? "Open LocalSend on your iPhone, allow local network access and check that both devices are on the same Wi-Fi.\n\nYou can also enter the IP address shown in LocalSend." : "Öffne LocalSend auf dem iPhone und erlaube den Zugriff auf das lokale Netzwerk. Prüfe, ob beide Geräte im selben WLAN sind.\n\nDu kannst auch die IP-Adresse aus LocalSend eingeben.";
    public static string PickPeer => English ? "Choose iPhone on Wi-Fi" : "iPhone im WLAN auswählen";
    public static string MatchPeer => English ? "Match the name and IP address to those in LocalSend." : "Vergleiche den Gerätenamen und die IP-Adresse mit der Anzeige in LocalSend.";
    public static string IPv4Hint => English ? "Enter a local IPv4 address, e.g. 192.168.1.24" : "Lokale IPv4-Adresse eingeben, z. B. 192.168.1.24";
    public static string CheckRecipient => English ? "Check recipient" : "Empfänger prüfen";
    public static string ConfirmRecipient => English ? "Confirm recipient" : "Empfänger bestätigen";
    public static string ConfirmSend => English ? "Confirm transfer" : "Senden bestätigen";
    public static string Sent => English ? "Sent" : "Gesendet";
    public static string Partial => English ? "Some files were declined" : "Auswahl teilweise angenommen";
    public static string OriginalsStay => English ? "\n\nOriginals stay on your PC." : "\n\nDie Originale bleiben auf dem PC.";
    public static string Kept => English ? " Your selection is saved." : " Deine Auswahl bleibt erhalten.";
    public static string RetryPin => English ? "Enter the PIN from LocalSend and try again." : "Bitte die PIN aus LocalSend eingeben und erneut senden.";
    public static string CanceledHint => English ? "Your selection is saved. Files already sent will stay on your iPhone." : "Die Auswahl bleibt erhalten. Bereits übertragene Dateien bleiben auf dem iPhone.";
    public static string CheckWifi => English ? "Check Wi-Fi, IP address and HTTPS in LocalSend (port 53317). Search again if the certificate has changed." : "Prüfe WLAN, IP-Adresse und HTTPS in LocalSend (Port 53317). Suche das Gerät erneut, falls sich das Zertifikat geändert hat.";
    public static string ConnectionFailed => English ? "Connection failed. Open LocalSend on your iPhone and check the device again." : "Die Verbindung ist fehlgeschlagen. Öffne LocalSend auf dem iPhone und prüfe das Gerät erneut.";
    public static string Failed => English ? " failed" : " fehlgeschlagen";

    public static string BadPath => English ? "Invalid file path." : "Unzulässiger Dateipfad.";
    public static string LinkedPath => English ? "Links are not allowed in the destination path." : "Verknüpfungen im Zielpfad sind nicht zugelassen.";
    public static string OutsideArchive => English ? "Path outside the archive." : "Pfad liegt außerhalb des Archivs.";
    public static string SourceSizeChanged => English ? "Source file size changed: " : "Die Größe der Quelldatei hat sich geändert: ";
    public static string Verifying => English ? "Verifying · " : "Prüfen · ";
    public static string Copying => English ? "Copying · " : "Kopieren · ";
    public static string PickMedia => English ? "Select media first." : "Bitte zuerst Medien auswählen.";
    public static string SeparateFolders => English ? "Source and destination must be separate folders." : "Quelle und Ziel müssen getrennte Ordner sein.";
    public static string DuplicateTargets => English ? "The selection contains duplicate destination names." : "Die Auswahl enthält doppelte Zielnamen.";
    public static string InvalidJournal => English ? "Invalid log folder." : "Ungültiges Protokollverzeichnis.";
    public static string TooManyVersions => English ? "Too many versions with the same name in the archive." : "Zu viele gleichnamige Fassungen im Archiv.";
    public static string ChecksumMismatch => English ? "Checksum mismatch: " : "Prüfsumme weicht ab: ";
    public static string Verified => English ? "Verified · " : "Geprüft · ";
    public static string AmbiguousFiles => English ? "Some originals or edits could not be matched reliably." : "Nicht alle Originale und Bearbeitungen sind eindeutig zugeordnet.";
    public static string Recheck => English ? "Comparing file groups on the device again …" : "Dateigruppen auf dem Gerät erneut vergleichen …";
    public static string InvalidTarget => English ? "Invalid destination." : "Ziel ungültig.";
    public static string ModifiedArchive => English ? "The archive has changed. Deletion stopped." : "Archiv wurde nachträglich verändert. Löschen gestoppt.";
    public static string Removing => English ? "Removing · " : "Entfernen · ";

    public static string NoWpd => English ? "No iPhone found over USB. Unlock it and tap “Trust”. Check your data cable and Apple Devices for Windows." : "Kein iPhone über USB gefunden. Entsperre es und bestätige „Vertrauen“. Prüfe auch das Datenkabel und Apple-Geräte für Windows.";
    public static string MultipleDevices => English ? "Multiple Apple devices detected. Connect only the iPhone you want to use." : "Mehrere Apple-Geräte erkannt. Bitte nur das gewünschte iPhone per USB verbinden.";
    public static string AmbiguousUsb => English ? "The USB folder structure is ambiguous. Reconnect your iPhone." : "Die USB-Ordnerstruktur ist nicht eindeutig. Bitte erneut verbinden.";
    public static string UnavailableUsb => English ? "This file is no longer in the device selection." : "Diese Datei ist nicht mehr in der Geräteauswahl.";
    public static string UsbChanged => English ? "USB file changed. Scan your iPhone again." : "USB-Datei hat sich geändert. Bitte iPhone neu einlesen.";
    public static string UnsafeRemoval => English ? "Windows could not confirm safe deletion. The original stays on the device." : "Keine sichere Löschfreigabe von Windows. Das Original bleibt auf dem Gerät.";
    public static string NoConfirmation => English ? "iOS did not confirm removal. Check your iPhone." : "iOS hat das Entfernen nicht bestätigt. Bitte iPhone prüfen.";
}
