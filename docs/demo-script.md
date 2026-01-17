# Bielik WPF Chat Demo – scenariusz live-demo

## 0. Setup przed wejściem na scenę

- Upewnij się, że:
  - **LM Studio** jest uruchomione z załadowanym modelem Bielik AI
  - Serwer API działa na `http://localhost:1234`
  - Model jest skonfigurowany jako `"model:1"` w LM Studio
  - Projekt został raz zbudowany (`dotnet build`), żeby uniknąć długiego restore na żywo
  - Aplikacja była już raz uruchomiona (sprawdzenie health check)

## 1. Start prezentacji

1. Powiedz krótko:
   - „Pokażę, jak w kilka minut odpalić lokalnego chatbota z modelem Bielik AI w WPF, używając LM Studio i systemu RAG.”
2. Pokaż strukturę repo w IDE:
   - `Config/` - pliki JSON (DRY, bez hardcodowania)
   - `Documents/` - dokumenty RAG (tekstowe)
   - `Images/` - mapy pięter
   - `Services/` - logika biznesowa (RAG, chat)
   - `ViewModels/` - logika UI (MVVM)
   - `Views/` - interfejs użytkownika (XAML)

## 2. Kod – szybki przegląd (5-7 minut)

### 2.1 Architektura RAG

1. Otwórz `Services/RAG/TopicDetector.cs`:
   - Pokaż heurystykę wykrywania tematu (słowa kluczowe z `topic-mapping.json`)
   - Podkreśl, że wszystko jest w JSON (DRY)

2. Otwórz `Services/RAG/MapDetector.cs`:
   - Pokaż wykrywanie numeru sali (regex)
   - Mapowanie na piętro z `floor-mapping.json`

3. Otwórz `Services/RAG/PromptBuilder.cs`:
   - Pokaż budowanie system promptu z kontekstem RAG
   - Podkreśl, że prompty są w `prompts.json`

### 2.2 Główny serwis

4. Otwórz `Services/BielikChatService.cs`:
   - Pokaż metodę `CallModelStreamAsync` - trójfazowa orkiestracja:
     - FAZA 0: Wykrywanie tematu
     - FAZA 1: Wykrywanie mapy (jeśli lokalizacja)
     - FAZA 2: Budowanie odpowiedzi z kontekstem
   - Podkreśl streaming (Server-Sent Events)
   - Pokaż health check (`CheckHealthAsync`)

### 2.3 UI (MVVM)

5. Otwórz `ViewModels/MainViewModel.cs`:
   - Pokaż `ObservableCollection<ChatMessage>`, `UserInput`, `SendCommand`
   - Pokaż `DebugInfo` (temat + mapa) - pomocne dla prezentacji

6. Otwórz `Views/MainWindow.xaml`:
   - Pokaż listę wiadomości, pole tekstowe, przycisk „Wyślij”
   - Pokaż pasek statusu z debug info
   - Pokaż wyświetlanie obrazków map (`MapImage` binding)

## 3. Odpalenie aplikacji

1. Uruchom aplikację (F5 lub `dotnet run`).
2. Sprawdź status w stopce: "Model: gotowy" (health check)
3. Powiedz: „To jest lokalnie działający chatbot, bez chmury, oparty na Bieliku przez LM Studio API, z systemem RAG.”

## 4. Przykładowe pytania do modelu

### 4.1 Test RAG - różne tematy

1. **Lokalizacja** (z mapą):
   - „Gdzie jest sala 301?” 
   - **Oczekiwany efekt**: Pokaże mapę 3, debug info: "Temat: lokalizacja | Mapa: 3"

2. **Regulamin**:
   - „Jakie są zasady bezpieczeństwa w szkole?”
   - **Oczekiwany efekt**: Debug info: "Temat: regulamin"

3. **Kontakty**:
   - „Jaki jest numer telefonu do sekretariatu?”
   - **Oczekiwany efekt**: Debug info: "Temat: kontakty"

4. **Zajęcia**:
   - „Kiedy są zajęcia robotyki?”
   - **Oczekiwany efekt**: Debug info: "Temat: zajęcia"

5. **Żywienie**:
   - „Ile kosztuje obiad?”
   - **Oczekiwany efekt**: Debug info: "Temat: zywienie"

### 4.2 Test streaming

- Zadaj pytanie i pokaż, jak tokeny pojawiają się na bieżąco (streaming)

### 4.3 Test reset

- Kliknij "Reset rozmowy" i pokaż, że historia się czyści

## 5. Podsumowanie na żywo

1. Podkreśl 3 rzeczy:
   - Model działa **lokalnie**, bez chmury (LM Studio)
   - Kod jest **prosty i modularny** - SOLID, DRY, wszystko w JSON
   - **RAG działa** - system automatycznie wybiera odpowiednie dokumenty i mapy
   - Każdy może to odpalić: *repo → LM Studio → `dotnet run`*

2. Pokaż rozszerzalność:
   - Dodanie nowego tematu = plik `.txt` + wpis w JSON
   - Wszystko bez zmiany kodu (OCP - Open/Closed Principle)

3. Zaproś do:
   - Forkowania repo: [https://github.com/Maggio333/KluczborkChatbot.git](https://github.com/Maggio333/KluczborkChatbot.git)
   - Dodania własnych dokumentów RAG
   - Rozbudowy UI (historia sesji, zapisywanie promptów, itd.)

## 6. Q&A - potencjalne pytania

**Q: Dlaczego LM Studio zamiast bezpośredniego GGUF?**
A: LM Studio oferuje prostsze API (OpenAI-compatible), łatwiejsze zarządzanie modelami i streaming out-of-the-box.

**Q: Jak dodać nowy temat?**
A: 1) Dodaj plik `.txt` w `Documents/`, 2) Dodaj wpis w `topic-mapping.json` - gotowe!

**Q: Czy można użyć innego modelu?**
A: Tak, wystarczy załadować inny model w LM Studio i zmienić `"model:1"` w konfiguracji.

**Q: Jak działa wykrywanie mapy?**
A: Heurystyka (numer sali → piętro) + fallback do zapytania modelu, jeśli heurystyka nie zadziała.

---

**Czas prezentacji**: ~15-20 minut (kod: 5-7 min, demo: 5-7 min, Q&A: 3-5 min)
