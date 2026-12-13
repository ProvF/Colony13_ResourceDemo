# GUIDE-001 · Система ресурсов Colony13

За одно занятие соберём небольшую карту. Синий квадрат движется по WASD. Серый квадрат добавляет 10 единиц металла, зелёный круг даёт одно биоядро. При полном сборе на экране будет 140 и 8. При каждом запуске позиции выбираются заново.

![Старт карты в Unity](GuideScreenshots/01-Spawn.png)

## 1. Подготовьте пустой проект

Если вы открыли готовую копию, перейдите к разделу 8. Для повторения урока с нуля выберите в Unity Hub отдельную пустую папку, например E:\ResourceLesson. Не создавайте проект внутри Colony13.

1. В Hub → Installs выберите Unity **6000.3.15f1**. Потребуется редактор для Windows с поддержкой сборки Windows x86_64 на Mono.
2. Projects → New project → 2D (Built-In Render Pipeline). Назовите проект ResourceLesson и нажмите Create project. Дождитесь окончания импорта.
3. В Window → Package Management → Package Manager проверьте 2D Sprite 1.0.0, Input System 1.19.0 и Unity UI 2.0.0. Если пакет отсутствует, кнопка + → Install package by name позволяет ввести com.unity.2d.sprite, com.unity.inputsystem или com.unity.ugui и указанную версию. Встроенный модуль Physics 2D должен быть включён.
4. Edit → Project Settings → Player → Other Settings → Configuration → Active Input Handling → **Input System Package (New)**. Если Unity предложит перезапуск, согласитесь. Карта действий не нужна. В этой версии демо непосредственно читается клавиатура.
5. В окне Project нажмите правой кнопкой на Assets → Create → Folder. Создайте Scripts, Data, Prefabs и Scenes (существующую папку используйте повторно). В File → New Scene выберите пустую сцену Empty, затем File → Save As → Assets/Scenes/ResourceDemo.unity.
6. В Game выберите 1280 × 720 или 16:9. Если нужного разрешения нет, добавьте его через + в списке разрешений. Расчёт камеры и верхней панели сделан для 16:9. При узком окне края могут выйти за кадр.

## 2. Напишите семь скриптов

В Assets/Scripts для каждого заголовка ниже выполните Create → Scripting → MonoBehaviour Script либо Empty C# Script. Введите имя класса без расширения, откройте файл двойным щелчком, замените **всё** содержимое соответствующим блоком и сохраните в UTF-8. В первом файле базовый класс ScriptableObject. Его нельзя повесить на объект сцены. После создания всех файлов вернитесь в Unity и проверьте Window → General → Console. При ошибке сначала сверьте первую красную строку, имя файла и регистр букв.

### 2.1. ResourceDefinition.cs

Файл хранит постоянные свойства типа. Атрибут CreateAssetMenu добавляет пункт в меню создания ассетов. SerializeField показывает закрытое поле в Inspector, а свойства без сеттеров дают остальному коду доступ для чтения. Количество принадлежит игроку.

```csharp
using UnityEngine;

[CreateAssetMenu(menuName = "Colony13/Resource Definition")]
public sealed class ResourceDefinition : ScriptableObject
{
    [SerializeField, Tooltip("Уникальный ID с учётом регистра")] private string id;
    [SerializeField] private string displayName;

    // Один файл описывает все экземпляры ресурса на карте.
    public string Id => id;
    public string DisplayName => displayName;
}
```

### 2.2. PlayerInventory.cs

Awake вызывается при загрузке игрока. HashSet проверяет уникальность, включая пустые значения и повтор одной ссылки. При ошибке весь каталог остаётся закрытым. Металл и биоядра хранятся в словаре по ссылке на ассет. Другая копия ассета с тем же ID не заменяет оригинал. TryAdd возвращает признак успеха и посылает подписчикам определение и новый итог.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerInventory : MonoBehaviour
{
    [SerializeField] private ResourceDefinition[] resources;
    private readonly Dictionary<ResourceDefinition, int> balances = new();
    public event Action<ResourceDefinition, int> AmountChanged;

    private void Awake()
    {
        // Проверяем весь каталог до открытия инвентаря для подбора.
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in resources)
        {
            if (!item || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
            {
                Debug.LogError("Проверьте ссылки и уникальность ID ресурсов", this);
                return;
            }
        }
        foreach (var item in resources)
            balances.Add(item, 0);
    }

    public int GetAmount(ResourceDefinition item)
    {
        return item && balances.TryGetValue(item, out int value) ? value : 0;
    }

    public bool TryAdd(ResourceDefinition item, int amount)
    {
        // Не принимаем чужие определения и защищаем сумму от переполнения.
        if (!item || !balances.TryGetValue(item, out int current) ||
            amount <= 0 || amount > int.MaxValue - current)
            return false;

        balances[item] = current + amount;
        AmountChanged?.Invoke(item, balances[item]);
        return true;
    }
}
```

### 2.3. ResourcePickup.cs

При входе коллайдера в триггер Unity вызывает OnTriggerEnter2D. Поиск идёт от коллайдера вверх по иерархии. Без инвентаря предмет остаётся на месте. Флаг collected защищает от двойного начисления до фактического удаления объекта.

```csharp
using UnityEngine;

public sealed class ResourcePickup : MonoBehaviour
{
    [SerializeField] private ResourceDefinition resource;
    [SerializeField, Min(1)] private int amount = 10;
    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other.isTrigger || amount <= 0) return;
        var inventory = other.GetComponentInParent<PlayerInventory>();
        if (!inventory) return;

        // Destroy срабатывает позже. Сразу блокируем повторный вход.
        collected = true;
        if (inventory.TryAdd(resource, amount))
            Destroy(gameObject);
        else
            collected = false;
    }
}
```

### 2.4. PlayerMovement.cs

Update опрашивает клавиши каждый кадр. Противоположные направления компенсируются. FixedUpdate передаёт физике позицию на следующий шаг. При скорости 5 и шаге 0,02 секунды смещение равно 0,1 единицы.

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0)] private float speed = 5f;
    private Rigidbody2D body;
    private Vector2 movement;

    private void Awake() => body = GetComponent<Rigidbody2D>();

    private void Update()
    {
        var keys = Keyboard.current;
        movement = Vector2.zero;
        if (keys == null) return;
        if (keys.wKey.isPressed) movement.y++;
        if (keys.sKey.isPressed) movement.y--;
        if (keys.aKey.isPressed) movement.x--;
        if (keys.dKey.isPressed) movement.x++;
        // По диагонали скорость остаётся той же.
        movement.Normalize();
    }

    private void FixedUpdate()
    {
        body.MovePosition(body.position + movement * speed * Time.fixedDeltaTime);
    }
}
```

### 2.5. MapResourceSpawner.cs

Start вызывается один раз. Для каждой заявки выбирается точка внутри заданного прямоугольника. OverlapCircle проверяет и твёрдые стены, и игрока, и уже появившиеся триггеры. Достаточно одного совпадения. Буфер переиспользуется. Радиус 0,8 больше половины диагонали квадрата 0,5. Если все 80 попыток неудачны, пропускается один предмет и выводится предупреждение.

```csharp
using UnityEngine;

public sealed class MapResourceSpawner : MonoBehaviour
{
    [SerializeField] private ResourcePickup metalPrefab, bioCorePrefab;
    [SerializeField, Min(0)] private int metalCount = 14, bioCoreCount = 8;
    [SerializeField] private Vector2 mapMin = new(-9, -4.4f), mapMax = new(9, 4);
    [SerializeField, Tooltip("Зазор от центра до коллайдеров, включая другие предметы")]
    private float checkRadius = 0.8f;
    [SerializeField, Min(1)] private int attempts = 80;
    private readonly Collider2D[] hit = new Collider2D[1];

    private void Start()
    {
        Physics2D.SyncTransforms();
        Spawn(metalPrefab, metalCount);
        Spawn(bioCorePrefab, bioCoreCount);
    }

    private void Spawn(ResourcePickup prefab, int count)
    {
        if (!prefab)
        {
            Debug.LogError("Не назначен префаб ресурса", this);
            return;
        }
        for (int i = 0; i < count; i++)
        {
            if (!TryGetRandomPoint(out var point))
            {
                Debug.LogWarning("Нет свободной точки для " + prefab.name, this);
                continue;
            }
            Instantiate(prefab, point, Quaternion.identity);
            // Следующая проверка должна увидеть новый триггер.
            Physics2D.SyncTransforms();
        }
    }

    private bool TryGetRandomPoint(out Vector2 point)
    {
        var filter = new ContactFilter2D { useTriggers = true };
        // Ограничиваем поиск на случай полностью занятой карты.
        for (int i = 0; i < attempts; i++)
        {
            point = new Vector2(Random.Range(mapMin.x, mapMax.x),
                                Random.Range(mapMin.y, mapMax.y));
            if (Physics2D.OverlapCircle(point, checkRadius, filter, hit) == 0)
                return true;
        }
        point = default;
        return false;
    }
}
```

### 2.6. HudResourcePanel.cs

Каждый компонент обслуживает одну надпись. OnEnable подписывается и сразу читает остаток. При изменении чужого ресурса надпись остаётся прежней. OnDisable снимает подписку. Текст меняется по событию без опроса в Update.

```csharp
using UnityEngine;
using UnityEngine.UI;

public sealed class HudResourcePanel : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ResourceDefinition resource;
    [SerializeField] private Text label;

    private void OnEnable()
    {
        // Показываем остаток даже при повторном включении строки.
        inventory.AmountChanged += OnAmountChanged;
        OnAmountChanged(resource, inventory.GetAmount(resource));
    }

    private void OnDisable()
    {
        if (inventory) inventory.AmountChanged -= OnAmountChanged;
    }

    private void OnAmountChanged(ResourceDefinition item, int amount)
    {
        if (item == resource)
            label.text = resource.DisplayName + ": " + amount;
    }
}
```

### 2.7. CameraFollow.cs

В Assets/Scripts создайте ещё один MonoBehaviour Script с именем CameraFollow. Замените содержимое файла следующим кодом и сохраните его. Назначение компонента показано ниже, после создания Player.

```csharp
using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float zOffset = -10f;
    [SerializeField, Min(0.01f), Tooltip("Время сглаживания в секундах. Чем меньше, тем быстрее камера догоняет игрока.")]
    private float transitionTime = 0.22f;

    // SmoothDamp сохраняет скорость между кадрами.
    private Vector2 velocity;

    private void Awake()
    {
        // Масштаб задаётся стандартным полем Size компонента Camera.
        GetComponent<Camera>().orthographic = true;
    }

    private void LateUpdate()
    {
        if (!target) return;

        // Следуем после перемещения игрока, сохраняя глубину камеры.
        Vector2 position = Vector2.SmoothDamp(transform.position, target.position,
            ref velocity, transitionTime);
        transform.position = new Vector3(position.x, position.y, zOffset);
    }
}
```

Компонент адаптирован из Assets/Scripts/World/CameraFollow.cs проекта Colony13. В исходнике Follow сразу копирует координаты игрока, а SmoothDamp применяется для обзора базы. Здесь сглаживание работает при обычном слежении. Стратегический режим, управление строительством, перемещение карты вручную и зависимость от PixelPerfectCamera исключены.

RequireComponent гарантирует наличие Camera. В Awake включается ортографическая проекция. LateUpdate выполняется после Update и берёт текущую позицию игрока. Если цель ещё не назначена, камера остаётся на месте. Vector2.SmoothDamp постепенно приближает X и Y к цели. Параметр ref позволяет методу обновлять скорость, которая понадобится на следующем кадре. Координата Z всегда задаётся отдельно. Масштаб не перезаписывается скриптом.

## 3. Создайте два определения

В Project откройте Assets/Data. Дважды выполните Create → Colony13 → Resource Definition. Имя файла задаётся в Project, два остальных поля — в Inspector.

| Файл | Id | Display Name |
|---|---|---|
| Metal.asset | metal | Металл |
| BioCore.asset | bio-core | Биоядра |

Не добавляйте пробелы к ID. Всюду ниже перетаскивайте именно эти два файла из Project. Имя файла и отображаемое название можно отличать от ID.

## 4. Соберите карту и игрока

1. Hierarchy → Create → Camera. Назовите Main Camera, задайте Tag MainCamera, Position (0, 0, −10), Rotation (0, 0, 0), Projection Orthographic, Size 6, Clear Flags Solid Color, Background #E4EDF2. Достаточно одной камеры.
2. Создавайте фигуры в Hierarchy через 2D Object → Sprites → Square или Circle. У всех объектов карты Z = 0, поворот нулевой, Scale Z = 1, слой Default, Sprite Renderer → Order in Layer 0, непрозрачность 100%. Цвет вводите в поле Hexadecimal палитры Sprite Renderer → Color. У квадрата единичного масштаба ширина равна одной мировой единице.
3. Создайте квадрат Player в (0, 0), Scale (0.8, 0.8, 1), цвет #1763EF. Через Add Component добавьте Box Collider 2D (Size 1 × 1, Offset 0, Is Trigger выключен), Rigidbody 2D (Body Type Dynamic, Simulated включено, Gravity Scale 0, Constraints → Freeze Rotation Z включено, обе оси позиции свободны), Player Movement (Speed 5) и Player Inventory.
4. В Player Inventory раскройте Resources, размер 2. В Element 0 перетащите Metal.asset, в Element 1 — BioCore.asset. Тег Player не требуется.
5. Создайте квадрат West цвета #263950 и добавьте Box Collider 2D с теми же настройками, что у игрока. Rigidbody 2D здесь не нужен. Сделайте семь копий Ctrl+D, переименуйте и заполните таблицу. Меняйте Scale объекта, оставьте Size самого коллайдера 1 × 1. Все строки — отдельные корневые объекты.

| Имя | Position X, Y | Scale X, Y |
|---|---|---|
| West | −5, 1 | 1, 4 |
| East | 5, −1 | 1, 4 |
| North | 1.5, 2.6 | 4, 0.7 |
| South | −1.5, −2.6 | 4, 0.7 |
| Left | −10, 0 | 0.3, 10 |
| Right | 10, 0 | 0.3, 10 |
| Top | 0, 4.7 | 20.3, 0.3 |
| Bottom | 0, −5.1 | 20.3, 0.3 |

Сохраните сцену Ctrl+S. Нажмите Play и щёлкните в Game. Клавиша D должна привести игрока к левой грани East. Выйдите из Play перед настройкой остальных объектов, иначе изменения сцены могут потеряться.

### Настройка слежения за игроком

1. Выйдите из Play Mode. В Hierarchy выберите **Main Camera**. Оставьте её в корне сцены, вне Player. Задайте Tag MainCamera, Position (0, 0, −10), Rotation (0, 0, 0).
2. В компоненте Camera выберите Projection → Orthographic и **Size = 6**. Это половина видимой высоты мира. При 6 в кадр помещаются 12 единиц по вертикали. Уменьшите Size до 4 для приближения или увеличьте до 8 для более широкого обзора. Перемещение камеры по Z в ортографическом режиме не меняет масштаб.
3. Нажмите Add Component → Camera Follow. Перетащите объект **Player** из Hierarchy в Target. Укажите Z Offset = −10 и Transition Time = 0.22. Меньшее время ускоряет слежение. Это параметр сглаживания, а не фиксированная пауза перед движением.
4. Сохраните сцену Ctrl+S. Когда дойдёте до создания HUD, оставьте Canvas отдельным объектом с Render Mode → **Screen Space - Overlay**. Панель будет привязана к экрану при перемещении и изменении масштаба камеры.
5. После сборки сцены нажмите Play. Пройдите по диагонали W+D, затем отпустите клавиши. Камера плавно догонит игрока, а верхняя панель останется на месте. Измените Size с 6 на 4 в Play Mode. Объекты мира должны стать крупнее, размеры и положение HUD останутся прежними. После выхода проверьте, что Size снова равен 6.

Камера следует за игроком до края арены. При приближении к границе за ней виден фон. Если игрок движется, а кадр остаётся неподвижным, проверьте Target и флажок компонента Camera Follow.

## 5. Сделайте префабы

1. Создайте в сцене квадрат Metal и круг BioCore. У обоих Position (0, 0, 0), Scale (0.5, 0.5, 1). Установите цвет и компоненты по таблице. В обоих коллайдерах поставьте **Is Trigger**. Оставьте Offset (0, 0).
2. Добавьте каждому Resource Pickup и заполните поля Resource и Amount. Эти объекты неподвижны. Для события 2D достаточно Rigidbody 2D на игроке.

| Имя | Цвет | Коллайдер | Resource | Amount |
|---|---|---|---|---|
| Metal | #798899 | Box Collider 2D, Size 1 × 1 | Metal.asset | 10 |
| BioCore | #16B66B | Circle Collider 2D, Radius 0.5 | BioCore.asset | 1 |

3. Перетащите каждый объект из Hierarchy в Assets/Prefabs. Проверьте два файла .prefab. Уберите из **сцены** оба временных экземпляра, чтобы при старте игрок не получил лишние ресурсы. Сохраните файлы в Project.

## 6. Включите генерацию

Hierarchy → Create Empty → Spawner. Сбросьте Transform через Reset, добавьте Map Resource Spawner. Назначьте ссылки из Assets/Prefabs.

| Поле | Значение |
|---|---|
| Metal Prefab / Bio Core Prefab | Metal.prefab / BioCore.prefab |
| Metal Count / Bio Core Count | 14 / 8 |
| Map Min / Map Max | (−9, −4.4) / (9, 4) |
| Check Radius / Attempts | 0.8 / 80 |

При старте появятся копии префабов. Расположение может отличаться от иллюстраций. Для изменения размера карты согласуйте границы поиска со стенами и камерой.

## 7. Создайте HUD

1. Hierarchy → UI → Canvas, имя HUD. Render Mode → Screen Space - Overlay. Canvas Scaler → Scale With Screen Size, Reference Resolution 1280 × 720, Screen Match Mode Match Width Or Height, Match 0 (Width). Интерактивных кнопок нет. EventSystem и Graphic Raycaster для вывода текста не требуются.
2. На HUD создайте UI → Image с именем Bar. Source Image оставьте пустым, Color #15283F. В Rect Transform задайте Anchors Min (0, 1), Max (1, 1), Pivot (0.5, 1), Left и Right 0, Pos Y 0, Height 72.
3. Внутри Bar создайте четыре **UI → Legacy → Text**. Тип компонента UnityEngine.UI.Text. Укажите встроенный шрифт LegacyRuntime, Font Style Bold, Font Size 26, Alignment Middle Left, Best Fit выключен. Для каждой надписи Anchors Min = Max = Pivot = (0, 1), Pos Y 0, Height 72. Заполните остальные значения.

| Имя | Pos X | Width | Цвет | Text |
|---|---:|---:|---|---|
| Title | 34 | 370 | #79BAFF | COLONY  /  13 |
| Metal | 410 | 300 | #E1EBF7 | Металл: 0 |
| BioCore | 710 | 300 | #63F1B5 | Биоядра: 0 |
| Keys | 1020 | 255 | #FFFFFF | WASD   ·   ХОДЬБА |

4. На Metal и BioCore внутри Bar добавьте по Hud Resource Panel. В Inventory перетяните Player из Hierarchy. В Resource укажите соответствующий файл из Data. В Label перетащите Text с того же объекта. Сохраните сцену. Не путайте эти надписи с префабами карты.

## 8. Проверьте поведение

Откройте Assets/Scenes/ResourceDemo.unity, нажмите Play. В начале счётчики показывают нули. Проверьте WASD, диагонали и движение вдоль препятствий. Подойдите к одному квадрату и кругу. Клавиша взаимодействия не нужна. Каждый предмет исчезает, меняется только его счётчик. Вернитесь в ту же точку и убедитесь, что начисление не повторяется.

![Оба вида собраны по одному разу](GuideScreenshots/02-Pickup.png)

Соберите всё. В стандартной конфигурации 14 × 10 = 140, 8 × 1 = 8. Автоматического перезапуска нет. Выйдите из Play, запустите ещё раз и проверьте нули и новую раскладку.

![Итог сбора](GuideScreenshots/03-Clear.png)

Кадры получены при тесте в Unity Play Mode. Для записи камера выводила изображение в RenderTexture 1280 × 720, а Canvas временно переключался в Screen Space - Camera. В сохранённой сцене остаётся Overlay.

### Если что-то пошло не так

- Нет движения — дайте фокус Game, проверьте Input System и Simulated на Rigidbody 2D.
- Предмет толкает игрока — проверьте Is Trigger на префабе и суффикс 2D на обоих коллайдерах.
- Предмет остаётся на месте — проверьте Amount и совпадение ссылок с каталогом Player. При повторном ID в Console появится ошибка, регистрация всего каталога отменится.
- Счётчик стоит на нуле — проверьте Label, Resource и Inventory. В поле Label нужен Legacy Text.
- Для проверки занятой карты в учебной копии задайте обе границы (5, −1) внутри East. Ожидаются предупреждения об отсутствии места. Верните значения из раздела 6 перед сборкой.

## 9. Соберите Windows x64

1. Сохраните сцену. File → Build Profiles → Platforms → Windows. При необходимости выберите Switch Platform. Target Platform Windows, Architecture Intel 64-bit (x86_64). В Player Settings → Other Settings задайте Scripting Backend Mono.
2. В Scene List добавьте открытую сцену через Add Open Scenes. Оставьте включённой только ResourceDemo с индексом 0.
3. В Player Settings задайте Company Name Colony13, Product Name ResourceDemo. Resolution and Presentation → Fullscreen Mode Windowed, Default Screen Width 1280, Height 720, Resizable Window выключен.
4. Выключите Development Build, нажмите Build и выберите отдельную папку Builds/Windows. Имя приложения ResourceDemo.exe. Дождитесь сообщения об успешной сборке. Передавайте папку целиком вместе с ResourceDemo_Data, UnityPlayer.dll и остальными файлами.
5. Запустите exe, проверьте движение и оба подбора по разделу 8. Для выхода используйте Alt+F4.

## 10. Связь с исходниками Colony13

Все семь файлов написаны как самостоятельные адаптации. Сериализованные данные созданы заново.

| Исходник в Assets/Scripts Colony13 | Что сохранено и упрощено |
|---|---|
| Resources/ResourceDefinition.cs | ID с учётом регистра и название. Иконка исключена. |
| Resources/PlayerInventory.cs | Словарь, GetAmount, TryAdd и AmountChanged. Вместо Resources.LoadAll задан явный каталог из двух ссылок, старт всегда нулевой. Оплаты, списания и отладочные команды исключены. |
| Resources/ResourcePickup.cs | Триггер, проверка родителя, защита от повторного подбора. Убраны устаревшие ID, наследование и миграция старых полей. |
| World/MapResourceSpawner.cs | Случайные точки и OverlapCircle. Два обычных префаба без гнёзд, охраны и специальных зон. Учитываются также триггеры уже созданных предметов. |
| Player/PlayerMovement.cs | Нормализация и MovePosition в FixedUpdate. Вместо осей Input Manager используется Keyboard из Input System. Скорость 5. Режим неподвижности и зависимость от спрайта исключены. |
| UI/HudResourcePanel.cs и UI/GameHUDController.cs | Событийная схема первой панели и две подписи по образцу контроллера. В демо один скрипт HudResourcePanel на каждой строке. Нет оформления Colony13, TMP, игрового таймера и меню. |

Число предметов и размеры карты выбраны для одного экрана. Состояние живёт до закрытия сцены. Строительство, крафт, улучшения и расходование отсутствуют.
