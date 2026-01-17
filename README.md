# BielikWpfChatDemo

Prosty, edukacyjny przykład **chatbota WPF (.NET 8)** podłączonego do lokalnego modelu **Bielik AI** przez **LM Studio** (OpenAI-compatible REST API).

**Repozytorium**: [https://github.com/Maggio333/KluczborkChatbot.git](https://github.com/Maggio333/KluczborkChatbot.git)

**Autorzy**: Arkadiusz Słota

---

## 🎯 Cel projektu

Demonstracja prostego chatbota z **RAG (Retrieval Augmented Generation)** dla prezentacji technicznej. Projekt pokazuje:
- Integrację z lokalnym modelem LLM przez REST API
- System RAG z wieloma tematami i dokumentami
- Trójfazową orkiestrację (wykrywanie tematu → wykrywanie mapy → odpowiedź)
- Wzorce SOLID (SRP, DRY, DIP)
- Konfigurację przez pliki JSON (bez hardcodowania)

## 📋 Wymagania

- Windows 10/11 x64
- Zainstalowany **.NET 8 SDK** (`dotnet --version` ≥ 8.x)
- **LM Studio** uruchomione z załadowanym modelem Bielik AI na `http://localhost:1234`
- Model skonfigurowany jako `"model:1"` w LM Studio

## 🚀 Szybki start

1. **Sklonuj repozytorium**:
   ```bash
   git clone https://github.com/Maggio333/KluczborkChatbot.git
   cd BielikWpfChatDemo
   ```

2. **Uruchom LM Studio**:
   - Zainstaluj i uruchom [LM Studio](https://lmstudio.ai/)
   - Załaduj model Bielik AI
   - Upewnij się, że serwer API działa na `http://localhost:1234`

3. **Zbuduj i uruchom aplikację**:
   ```bash
   dotnet build
   dotnet run --project BielikWpfChatDemo
   ```

   Lub uruchom rozwiązanie w Visual Studio / Rider i naciśnij **F5**.

## 📁 Struktura projektu

```
BielikWpfChatDemo/
├── Config/                    # Pliki konfiguracyjne JSON (DRY)
│   ├── prompts.json          # Prompty systemowe
│   ├── topic-mapping.json   # Mapowanie tematów → dokumenty
│   ├── floor-mapping.json   # Mapowanie kierunków → piętra
│   ├── floor-names.json     # Nazwy pięter
│   └── map-descriptions.json # Opisy map
├── Documents/                # Dokumenty RAG (tekstowe)
│   ├── regulamin.txt
│   ├── informacje.txt
│   ├── kierunki.txt
│   ├── terminy.txt
│   ├── zajecia.txt
│   ├── kontakty.txt
│   ├── wydarzenia.txt
│   ├── biblioteka.txt
│   ├── zywienie.txt
│   ├── rozmieszczenie.txt
│   └── mapy.txt
├── Images/                   # Obrazki map pięter
│   ├── mapa0.png (parter)
│   ├── mapa1.png (pierwsze piętro)
│   └── ... (mapa2-5.png)
├── Services/
│   ├── BielikChatService.cs # Główny serwis chat (LM Studio API)
│   └── RAG/                 # Serwisy RAG (SOLID)
│       ├── DocumentLoader.cs
│       ├── TopicDetector.cs
│       ├── MapDetector.cs
│       ├── ContextFinder.cs
│       ├── PromptBuilder.cs
│       └── RagService.cs
├── ViewModels/
│   └── MainViewModel.cs     # Logika UI (MVVM)
└── Views/
    └── MainWindow.xaml      # Interfejs użytkownika
```

## 🏗️ Architektura

### Przepływ działania (Flow)

```
┌─────────────┐
│   Użytkownik │
│  (UI WPF)    │
└──────┬───────┘
       │ 1. Wprowadza pytanie
       ▼
┌─────────────────────┐
│  MainViewModel       │
│  - SendCommand       │
│  - IProgress<string> │
└──────┬──────────────┘
       │ 2. Wywołuje SendAsync
       ▼
┌─────────────────────┐
│  BielikChatService   │
│  - Historia rozmowy  │
└──────┬──────────────┘
       │ 3. Trójfazowa orkiestracja RAG
       ▼
┌─────────────────────────────────────────┐
│  FAZA 0: Wykrywanie tematu              │
│  ┌───────────────────────────────────┐  │
│  │ TopicDetector                     │  │
│  │ 1. Heurystyka (słowa kluczowe)    │  │
│  │ 2. Fallback: zapytanie do modelu  │  │
│  └───────────────────────────────────┘  │
└──────┬──────────────────────────────────┘
       │ Temat wykryty (np. "lokalizacja")
       ▼
┌─────────────────────────────────────────┐
│  FAZA 1: Wykrywanie mapy (jeśli lokalizacja)│
│  ┌───────────────────────────────────┐  │
│  │ MapDetector                        │  │
│  │ 1. Heurystyka (numer sali, kierunek)│ │
│  │ 2. Fallback: zapytanie do modelu  │  │
│  └───────────────────────────────────┘  │
└──────┬──────────────────────────────────┘
       │ Mapa wykryta (np. mapa:3)
       ▼
┌─────────────────────────────────────────┐
│  FAZA 2: Budowanie odpowiedzi           │
│  ┌───────────────────────────────────┐  │
│  │ ContextFinder                      │  │
│  │ - Filtruje dokumenty po temacie    │  │
│  │ - Zwraca kontekst z Documents/     │  │
│  └───────────────────────────────────┘  │
│  ┌───────────────────────────────────┐  │
│  │ PromptBuilder                      │  │
│  │ - Buduje system prompt             │  │
│  │ - Dodaje kontekst RAG              │  │
│  │ - Wymusza format <mapa:N>         │  │
│  └───────────────────────────────────┘  │
└──────┬──────────────────────────────────┘
       │ System prompt gotowy
       ▼
┌─────────────────────┐
│  LM Studio API       │
│  (localhost:1234)    │
│  - Streaming SSE     │
└──────┬──────────────┘
       │ 4. Tokeny odpowiedzi (streaming)
       ▼
┌─────────────────────┐
│  ChatMessage         │
│  - ExtractMapImage() │
│  - Wyświetla mapę    │
└─────────────────────┘
```

### Trójfazowa orkiestracja RAG:

#### **FAZA 0: Wykrywanie tematu** (`TopicDetector`)
- **Heurystyka**: Porównuje słowa kluczowe z `topic-mapping.json` z zapytaniem użytkownika
- **Fallback**: Jeśli heurystyka nie zadziała, wysyła zapytanie do modelu z promptem z `prompts.json` (sekcja `topicDetection`)
- **Wynik**: ID tematu (np. `"lokalizacja"`, `"regulamin"`, `"kontakty"`)

#### **FAZA 1: Wykrywanie numeru mapy** (`MapDetector`) - tylko dla tematu "lokalizacja"
- **Heurystyka**: 
  - Wyciąga numer sali z zapytania (regex: `\d{3}`)
  - Sprawdza kierunek studiów z `floor-mapping.json`
  - Mapuje numer sali na piętro (np. 301 → piętro 3)
- **Fallback**: Jeśli heurystyka nie zadziała, wysyła zapytanie do modelu z promptem z `prompts.json` (sekcja `mapDetection`)
- **Wynik**: Numer mapy (0-5) lub `null`

#### **FAZA 2: Budowanie system promptu z kontekstem** (`PromptBuilder`)
- **ContextFinder**: 
  - Filtruje dokumenty z `Documents/` na podstawie wykrytego tematu
  - Dla krótkich dokumentów (<1000 znaków) zwraca cały dokument
  - Dla dłuższych również zwraca cały dokument (uproszczona logika)
- **PromptBuilder**:
  - Buduje system prompt z kontekstem RAG
  - Dodaje instrukcje formatowania (np. `<mapa:N>` na początku)
  - Wymusza użycie tylko informacji z dokumentów (anty-fabrication)
- **Wynik**: Gotowy system prompt z kontekstem

### Wzorce projektowe:

- **SOLID**: 
  - **SRP**: Każdy serwis ma jedną odpowiedzialność (`TopicDetector` → tylko wykrywanie tematu, `MapDetector` → tylko wykrywanie mapy)
  - **DIP**: Dependency Injection przez `Microsoft.Extensions.DependencyInjection` - wszystkie zależności przez interfejsy
  - **OCP**: Łatwe rozszerzanie przez dodanie nowych tematów w JSON (bez zmiany kodu)
- **DRY**: Wszystkie stringi w plikach JSON (`Config/`), brak duplikacji
- **MVVM**: Separacja logiki (ViewModel) od widoku (XAML)

### Komponenty systemu:

#### **BielikChatService** (`Services/BielikChatService.cs`)
- Zarządza historią rozmowy (`List<ChatMessage>`)
- Komunikuje się z LM Studio przez `HttpClient`
- Implementuje streaming odpowiedzi (Server-Sent Events)
- Koordynuje trójfazową orkiestrację RAG

#### **RAG Services** (`Services/RAG/`)
- **`DocumentLoader`**: Ładuje dokumenty z `Documents/` do pamięci
- **`TopicDetector`**: Wykrywa temat rozmowy (heurystyka + fallback do modelu)
- **`MapDetector`**: Wykrywa numer mapy dla pytań o lokalizacje
- **`ContextFinder`**: Filtruje i zwraca odpowiedni kontekst z dokumentów
- **`PromptBuilder`**: Buduje prompty systemowe z kontekstem RAG
- **`RagService`**: Facade łączący wszystkie powyższe serwisy

#### **MainViewModel** (`ViewModels/MainViewModel.cs`)
- Zarządza stanem UI (`ObservableCollection<ChatMessage>`)
- Obsługuje komendy (`SendCommand`, `ResetCommand`)
- Wyświetla status i debug info (temat, mapa)
- Obsługuje przerwanie async tasków (`CancellationTokenSource`)

#### **ChatMessage** (`Models/ChatMessage.cs`)
- Reprezentuje pojedynczą wiadomość (role, content)
- Automatycznie wyciąga obrazek mapy z tagu `<mapa:N>` w treści
- Implementuje `INotifyPropertyChanged` dla bindingów WPF

## ⚙️ Konfiguracja

### Pliki JSON w `Config/`:

- **`prompts.json`**: Wszystkie prompty systemowe
  - `topicDetection`: Prompt do wykrywania tematu
  - `mapDetection`: Prompt do wykrywania mapy
  - `systemPrompt`: Główny prompt z kontekstem RAG
  
- **`topic-mapping.json`**: Mapowanie tematów
  - Lista tematów z ID, nazwą, słowami kluczowymi i powiązanymi dokumentami
  - Przykład: `{"id": "lokalizacja", "keywords": ["gdzie", "sala", "piętro"], "documentNames": ["mapy", "rozmieszczenie"]}`
  
- **`floor-mapping.json`**: Mapowanie kierunków studiów i wzorców pięter
  - Kierunki studiów → numery pięter
  - Wzorce numerów sal → piętra
  
- **`floor-names.json`**: Czytelne nazwy pięter
  - `"0": "parter"`, `"1": "pierwsze piętro"`, itd.
  
- **`map-descriptions.json`**: Opisy dostępnych map
  - Używane w promptach do wykrywania mapy

### Dokumenty w `Documents/`:

Wszystkie dokumenty tekstowe używane przez RAG. Każdy dokument odpowiada jednemu lub kilku tematom (zdefiniowanym w `topic-mapping.json`).

**Jak dodać nowy temat:**
1. Utwórz plik `Documents/nowy-temat.txt` z treścią
2. Dodaj wpis w `Config/topic-mapping.json`:
   ```json
   {
     "id": "nowy-temat",
     "name": "Nazwa tematu",
     "keywords": ["słowo1", "słowo2", "słowo3"],
     "documentNames": ["nowy-temat"]
   }
   ```

System automatycznie wykryje nowy temat i użyje odpowiedniego dokumentu!

## 🎨 Funkcje

- ✅ **Streaming odpowiedzi** (Server-Sent Events) - tokeny pojawiają się na bieżąco
- ✅ **Wykrywanie tematu rozmowy** (10 tematów: lokalizacja, regulamin, kontakty, zajęcia, itd.)
- ✅ **Automatyczne wyświetlanie map** dla pytań o lokalizacje (obrazy z `Images/`)
- ✅ **Filtrowanie dokumentów** na podstawie tematu (tylko relevant context)
- ✅ **Debug info w stopce** (wykryty temat i mapa) - pomocne podczas prezentacji
- ✅ **Reset rozmowy** z przerwaniem async tasków (`CancellationToken`)
- ✅ **Health check modelu** (status w stopce: "Model: gotowy" / "Model: nie odpowiada")
- ✅ **Walidacja konfiguracji** przy starcie (sprawdza wszystkie pliki JSON)

## 📝 Przykładowe pytania

- **Lokalizacja**: "Gdzie jest sala 301?" → pokaże mapę 3
- **Regulamin**: "Jakie są zasady bezpieczeństwa?" → temat: regulamin
- **Kontakty**: "Jaki jest numer telefonu do sekretariatu?" → temat: kontakty
- **Zajęcia**: "Kiedy są zajęcia robotyki?" → temat: zajęcia
- **Żywienie**: "Ile kosztuje obiad?" → temat: żywienie
- **Wydarzenia**: "Jakie wydarzenia są w tym miesiącu?" → temat: wydarzenia

## 🔧 Rozszerzanie

### Dodanie nowego tematu:

1. Utwórz plik `Documents/nowy-temat.txt` z treścią
2. Dodaj wpis w `Config/topic-mapping.json`:
   ```json
   {
     "id": "nowy-temat",
     "name": "Nazwa tematu",
     "keywords": ["słowo1", "słowo2"],
     "documentNames": ["nowy-temat"]
   }
   ```

System automatycznie wykryje nowy temat i użyje odpowiedniego dokumentu!

### Dodanie nowej mapy:

1. Dodaj obrazek `Images/mapa6.png` (dla 6. piętra)
2. Zaktualizuj `Config/floor-names.json`: `"6": "szóste piętro"`
3. Zaktualizuj `Config/map-descriptions.json`: dodaj opis mapy 6

## 📚 Dokumentacja

- `docs/demo-script.md` - Scenariusz demo dla prezentacji

## 🛠️ Technologie

- **.NET 8** (WPF) - framework UI
- **LM Studio** (OpenAI-compatible API) - serwer lokalnego modelu
- **Microsoft.Extensions.DependencyInjection** (DI) - zarządzanie zależnościami
- **System.Text.Json** - serializacja konfiguracji JSON
- **HttpClient** - komunikacja z LM Studio API
- **Server-Sent Events (SSE)** - streaming odpowiedzi

## 🔍 Debugowanie

### Debug info w UI:
- W stopce aplikacji wyświetla się: `"Temat: {topicId} | Mapa: {mapNumber}"`
- Pomaga zrozumieć, jak system interpretuje pytania

### Logi:
- Wszystkie błędy są wyświetlane w UI (w treści wiadomości asystenta)
- Walidacja konfiguracji przy starcie pokazuje błędy w `MessageBox`

## 📄 Licencja

Projekt edukacyjny - użyj zgodnie z potrzebami.

---

**Autorzy**: Arkadiusz Słota

**Repozytorium**: [https://github.com/Maggio333/KluczborkChatbot.git](https://github.com/Maggio333/KluczborkChatbot.git)

**Gotowe do prezentacji!** 🚀
