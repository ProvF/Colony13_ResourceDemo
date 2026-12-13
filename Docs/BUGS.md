# Наблюдения

## DEMO-001 · Поисковый индекс редактора

- Серьёзность низкая. Открыто, влияния на игровой код не обнаружено.
- При запуске Unity 6000.3.15f1 в batchmode с немедленным переходом к Play Mode через EditorApplication.EnterPlaymode в части прогонов возникает ArgumentOutOfRangeException в UnityEditor.Search.SearchDatabase.EnumerateAll → GetDefaultSearchDatabase → SearchInit.IndexationOnStartup.
- Ожидается инициализация поиска без исключений. Фактически исключение записано в локальные play.log, play3.log, play4.log и play5.log. Проверки продолжают выполняться.
- Источник стека — внутренний код Unity Editor, точная причина не установлена. Скриптов демо в стеке нет. В журнале запуска Player это исключение отсутствует.
