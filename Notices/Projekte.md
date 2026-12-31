# Lichtkaje 0.3.1 – verwendete Komponenten

Die eigenständige Windows-Anwendung greift auf die folgenden öffentlich dokumentierten Schnittstellen und Entwurfsansätze zurück.

- [Rollport](https://github.com/artificiadrian/rollport/tree/363673bbb07d6ab72e97d7cd5efe55ddec7e1cd6) von artificiadrian, MIT. Das Auffinden von FullSizeRender, das Benennungsschema, die Zuordnung von Live Photos und die getrennte Behandlung von Änderungen orientieren sich an phone.rs. In Lichtkaje wurde dieser Teil in C# mit libimobiledevice umgesetzt. Rollport selbst wird nicht gestartet.
- [iPhone Media Transfer](https://github.com/Photon-Security/iPhone_Media_Transfer/tree/f7424274e9ee081278cb84d3c00c132820edd310) von PhotonSec, MIT. Vorbild für WPD-Gerätezugriff, Importprotokoll und verschiebesichere Prüfung. Die Windows-Integration in Lichtkaje verwendet die MediaDevices-API und eigenen C#-Code.
- [LocalSend-Protokoll](https://github.com/localsend/protocol/tree/62bd3406ec80d62f2ed46269cdc06c4dcc391083) für Erkennung und Senden an eine LocalSend-App. Lichtkaje enthält eine eigene Implementierung des v2-Senders.
- Das unveränderte [App-Logo von LocalSend](https://github.com/localsend/localsend/blob/main/app/assets/img/logo-512.png) kennzeichnet die Empfangs-App. Herkunft und Apache-Lizenz stehen in [LocalSend.txt](LocalSend.txt).
- [MediaDevices 2.0.0](https://www.nuget.org/packages/MediaDevices/2.0.0) von Ralf Beckers, MIT.
- Aus [iMobileDevice-net 1.3.17](https://www.nuget.org/packages/iMobileDevice-net/1.3.17) stammen die nativen, dynamisch geladenen Windows-Bibliotheken. [Quellprojekt](https://github.com/libimobiledevice-win32/imobiledevice-net/tree/d043dda518cc4df830c37f8c85d3f19384978541) und Upstream-Projekte [libimobiledevice](https://github.com/libimobiledevice/libimobiledevice), [libplist](https://github.com/libimobiledevice/libplist), [libusbmuxd](https://github.com/libimobiledevice/libusbmuxd). Lizenztexte im gleichen Verzeichnis. Die DLLs liegen separat im Unterordner Apple. Microsoft Visual C++ Runtime ist eine Laufzeitkomponente von Microsoft.
- This product includes software developed by the OpenSSL Project for use in the OpenSSL Toolkit (https://www.openssl.org/). This product includes cryptographic software written by Eric Young (eay@cryptsoft.com).

Die Software ist eine lokale Entwicklungsversion für den eigenen Gebrauch. Die Projekte sind unabhängig von Lichtkaje.
