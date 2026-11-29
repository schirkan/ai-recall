# Spec 0019 — Einheitliches Capture-Persistenz-Schema

- **Status:** Implementiert und lokal verifiziert
- **Owner:** AI Recall
- **Datum:** 2026-11-29

Alle App-Reader schreiben in **ein** Pfadschema und **ein** Frontmatter-Template.
Reader liefern nur noch den Markdown-Body plus kuratierte Attribute; Pfad, Frontmatter
und Attribut-Politik liegen zentral in `AiRecall.Core/Persistence`.

## Motivation

Ein Review hat drei Inkonsistenzen gezeigt:

1. **Mehrere Pfadschemata.** Der Capture-Pfad war
   `{root}/{yyyy-MM-dd}/{process}/{HHmmss-fff}.md`, der Outlook-Mail-Log nutzte
   `{root}/{yyyy-MM-dd}/outlook-mail/{HHmmss}-{direction}-{entryIdShort}.md`,
   Teams und OneNote dokumentierten eigene Unterverzeichnisse
   (`ms-teams/`, `onenote/`).
2. **Reader-eigenes Frontmatter.** Teams, OneNote und Outlook bauten jeweils ein
   eigenes YAML-Frontmatter in den Markdown-Body. Dadurch gab es zwei Frontmatter-Blocke
   in einer Datei und je Reader eine eigene Feldliste.
3. **Technische Attribute im Frontmatter.** `source`, `strategy`,
   `contentSource`, `hasContent`, `includeTags`, `senderCount`,
   `titleKind`, `hasFullPath` und `uiaContent` waren persistiert, obwohl sie
   reine Implementierungsdetails sind und fuer die spaetere menschliche
   Durchsicht keinen Wert haben.

## Ein Pfadschema

Es gilt fuer **alle** Reader und fuer den Capture-Pfad:

```
{root}/{yyyy-MM-dd}/{source}/{base}{suffix}.md
```

- `{source}` = Prozessname bzw. Reader-Quelle (z. B. `OUTLOOK`, `onenote`,
  `ms-teams`).
- `{base}` = `HHmmss-fff`.
- `{suffix}` = `.content` fuer Fenster-gebundene Reader-Content,
  `.mail` fuer den Outlook-Mail-Log, `.reader` fuer Reader-Dokumente ohne
  Fenster-Bezug.
- Der Screenshot-Pfad bleibt `{root}/{yyyy-MM-dd}/{process}/{base}.png`.

Es gibt keine reader-spezifischen Sonderverzeichnisse mehr. Der zentrale Writer
ist `CaptureWriter.WriteReaderDocument` bzw. `CaptureWriter.WriteContent`.

## Ein Frontmatter-Template

`CaptureWriter` erzeugt das Frontmatter zentral
(`CaptureWriter.AppendReaderFrontmatter`):

```yaml
---
timestamp: 2026-11-29T13:44:12.0000000+01:00
kind: outlook-mail
reader: Outlook
readerVersion: 1.0.0
context: Rechnung Nr. 42
entryId: "0000A1B2..."
from: alice@example.com
subject: Rechnung Nr. 42
---
```

Die Reihenfolge ist: Core-Felder, dann die kuratierten Attribute in der
Reihenfolge, in der der Reader sie liefert. Reader schreiben **kein**
Frontmatter in den Body mehr — sie liefern nur Markdown. Escaping und
Quoting laufen zentral ueber `YamlScalar`.

## Attribut-Politik

Persistiert werden ausschliesslich Felder, die als Identifier dienen oder fuer
die spaetere menschliche Durchsicht sinnvoll sind. Die Allowlist liegt in
`AiRecall.Core/Persistence/CaptureAttributes.cs`:

| Kategorie | Felder |
| --- | --- |
| Identifier | `url`, `path`, `filePath`, `fileName`, `entryId`, `pageId`, `chatId` |
| Review-relevant | `tabTitle`, `subject`, `from`, `folder`, `receivedTime`, `unread`, `direction`, `pageTitle`, `notebook`, `section`, `lastModified`, `attachments`, `chatTitle`, `chatType`, `isMeeting`, `senders`, `pageInfo`, `isUntitled` |

Nicht persistiert werden:

- **Rein technische Felder** — `source`, `strategy`, `contentSource`,
  `hasContent`, `includeTags`, `senderCount`, `titleKind`, `hasFullPath`
  und vergleichbare Implementierungsdetails. Sie bleiben im Reader-Ergebnis
  fuer die Laufzeit, werden aber nicht geschrieben.
- **Pipeline-Transport-Felder** — `uiaContent`. Das Feld wird waehrend der
  Konvertierung transportiert und nach erfolgreicher Konvertierung
  (`conversion: done` bzw. `partial`) aus dem Frontmatter entfernt; der
  Inhalt steht dann im Markdown-Body.
- **Leere Werte** — ein Attribut ohne Inhalt wird nicht geschrieben.

## Betroffene Reader

| Reader | Aenderung |
| --- | --- |
| Browser | `url`, `tabTitle`; technische Felder entfernt |
| Outlook | Mail-Log nutzt das zentrale Schema; `entryId`, `from`, `subject`, `folder`, `receivedTime`, `unread`, `direction` |
| OneNote | liefert nur Body + `pageId`, `pageTitle`, `section`, `notebook`, `lastModified`, `attachments` |
| Teams | liefert nur Body + `chatId`, `chatTitle`, `chatType`, `isMeeting`, `senders` |
| Notepad | `filePath`, `fileName` |
| Explorer | `path` |
| PDF | `filePath`, `pageInfo` |
| Word/Excel/PowerPoint | `filePath`, `fileName`; `uiaContent` nur als Transport |

## Vertrag fuer App-Reader

`AppReaderResult.Extra` hat zwei Rollen:

- **Persistierte Attribute** — Identifier und Review-Infos laut Allowlist.
- **Transport-Felder** — `uiaContent` fuer die Konvertierungs-Pipeline.

Neue Felder werden nur dann aufgenommen, wenn sie in die Allowlist passen.
Technische Felder gehoeren nicht in `Extra`, sondern in die interne
Reader-Logik.

## Verifikation

```powershell
dotnet build AiRecall.sln -c Release --no-incremental
dotnet test AiRecall.sln -c Release --no-build
```

Ergebnis: 874/874 Release-Tests, Build ohne Warnungen. Neue
`CapturePersistenceContractTests` sichern Pfadschema, Frontmatter-Template,
Attribut-Filter und das Entfernen von `uiaContent` ab.

Betroffene fruehere Specs: [0004](0004-app-reader.md),
[0010](0010-onenote-app-reader.md), [0011](0011-teams-app-reader.md).
