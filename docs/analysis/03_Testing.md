# Тестирование

## 1) Unit Test для функции определения времени последнего изменения

Целевая функция: `DateTimeHelper.GetCurrentEditDateTime()`.
В проекте она используется при сохранении услуг (`ServiceController.AddService`/`UpdateService`) для поля `LastModifiedAt`.

Пример unit-тестов (xUnit):

```csharp
using System;
using MatheeBookingSystem.Helpers;
using Xunit;

namespace MatheeBookingSystem.Tests;

public class DateTimeHelperTests : IDisposable
{
    public DateTimeHelperTests()
    {
        DateTimeHelper.ResetNowProvider();
    }

    public void Dispose()
    {
        DateTimeHelper.ResetNowProvider();
    }

    [Fact]
    public void GetCurrentEditDateTime_Returns_CustomProviderValue()
    {
        var expected = new DateTime(2026, 4, 17, 12, 30, 0, DateTimeKind.Utc);
        DateTimeHelper.SetNowProvider(() => expected);

        var actual = DateTimeHelper.GetCurrentEditDateTime();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SetNowProvider_Throws_WhenProviderIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => DateTimeHelper.SetNowProvider(null!));
    }

    [Fact]
    public void GetCurrentEditDateTime_CanReturn_LocalKind()
    {
        var expected = new DateTime(2026, 4, 17, 15, 0, 0, DateTimeKind.Local);
        DateTimeHelper.SetNowProvider(() => expected);

        var actual = DateTimeHelper.GetCurrentEditDateTime();

        Assert.Equal(DateTimeKind.Local, actual.Kind);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GetCurrentEditDateTime_CanReturn_UtcKind()
    {
        var expected = new DateTime(2026, 4, 17, 15, 0, 0, DateTimeKind.Utc);
        DateTimeHelper.SetNowProvider(() => expected);

        var actual = DateTimeHelper.GetCurrentEditDateTime();

        Assert.Equal(DateTimeKind.Utc, actual.Kind);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ResetNowProvider_Restores_DefaultProvider()
    {
        DateTimeHelper.SetNowProvider(() => new DateTime(2000, 1, 1));
        DateTimeHelper.ResetNowProvider();

        var before = DateTime.Now.AddSeconds(-2);
        var actual = DateTimeHelper.GetCurrentEditDateTime();
        var after = DateTime.Now.AddSeconds(2);

        Assert.InRange(actual, before, after);
    }
}
```

## 2) Тест-кейсы функций приложения

Формат: `номер / название / функция / шаги / ожидаемый / фактический / комментарии`.

| Номер | Название | Функция | Шаги | Ожидаемый | Фактический | Комментарии |
|---:|---|---|---|---|---|---|
| 1 | Успешный вход | `AuthController.Login` | 1) Ввести `user1`/`1234`; 2) Нажать "Войти" | Возвращается объект пользователя с ролью; переход на страницу услуг | Совпало (по анализу кода) | Проверка в `LoginPage.OnLoginClick` |
| 2 | Регистрация с занятым логином | `AuthController.Register` | 1) Ввести существующий логин; 2) Нажать "Зарегистрироваться" | Ошибка: "Логин уже занят." | Совпало (по анализу кода) | Проверка `dbContext.Users.Any(x => x.Login == login)` |
| 3 | Запись при недостаточном балансе | `AppointmentController.AddAppointment` | 1) Выбрать дорогую услугу; 2) Баланс меньше цены; 3) Создать запись | Отказ с сообщением о недостатке средств | Совпало (по анализу кода) | Списание не выполняется |
| 4 | Пополнение баланса невалидной суммой | `UserController.TopUpBalance` | 1) Ввести `0` или отрицательное значение; 2) Нажать "Пополнить" | Ошибка: "Сумма должна быть больше нуля." | Совпало (по анализу кода) | Валидация до записи в БД |
| 5 | Отзыв для непривязанного мастера | `ReviewController.AddReview` | 1) Передать `serviceId` и `masterId`, которых нет в `serviceMasters`; 2) Сохранить | Ошибка: "Выбранный мастер не привязан к услуге." | Совпало (по анализу кода) | Исключает несвязанные отзывы |

## 3) Сводка тестирования на 17.04.2026

- Выполнено: `dotnet build`.
- Результат: успешно, `0` ошибок, `0` предупреждений.
- Автозапуск unit-тестов: не выполнен, так как в текущем решении отсутствует отдельный тестовый проект.
