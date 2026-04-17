# Диаграммы MatheeBookingSystem

Ниже диаграммы по проекту. Названия каждой диаграммы содержат тип диаграммы и пользователя (`User`).

## Activity_User_MatheeBookingSystem

```mermaid
flowchart TD
    A[User: открывает приложение] --> B[Вход в систему]
    B -->|Успех| C[Просмотр услуг]
    B -->|Ошибка| B

    C --> D{Выбрана услуга?}
    D -->|Нет| C
    D -->|Да| E[Открыть окно записи]

    E --> F{Баланс >= Цена?}
    F -->|Нет| G[Пополнить баланс]
    G --> C
    F -->|Да| H[Создать запись]

    H --> I[Получить номер очереди]
    I --> J[Просмотреть запись в разделе Записи]

    J --> K[После оказания услуги оставить отзыв]
    K --> L[Завершение сценария]
```

## UseCase_User_MatheeBookingSystem

```mermaid
flowchart LR
    user([User])
    master([Master])
    moderator([Moderator])
    admin([Admin])

    uc1((Авторизация))
    uc2((Регистрация))
    uc3((Поиск и фильтрация услуг))
    uc4((Запись на услугу))
    uc5((Пополнение баланса))
    uc6((Добавление отзыва))
    uc7((Просмотр/обработка записей))
    uc8((Отправка заявки на повышение))
    uc9((Модерация заявок на повышение))
    uc10((Управление пользователями))
    uc11((Управление мастерами))
    uc12((Добавление/редактирование услуг))

    user --> uc1
    user --> uc2
    user --> uc3
    user --> uc4
    user --> uc5
    user --> uc6

    master --> uc1
    master --> uc7
    master --> uc8

    moderator --> uc1
    moderator --> uc9
    moderator --> uc12

    admin --> uc1
    admin --> uc10
    admin --> uc11
    admin --> uc12
```

## ER_User_MatheeBookingSystem

```mermaid
erDiagram
    ROLES ||--o{ USERS : "roleId"
    USERS ||--o| MASTERS : "userId"
    SERVICECATEGORIES ||--o{ SERVICES : "categoryId"
    COLLECTIONS ||--o{ SERVICES : "collectionId"

    SERVICES ||--o{ SERVICEMASTERS : "serviceId"
    MASTERS ||--o{ SERVICEMASTERS : "masterId"

    USERS ||--o{ APPOINTMENTS : "userId"
    SERVICES ||--o{ APPOINTMENTS : "serviceId"
    MASTERS ||--o{ APPOINTMENTS : "masterId"

    USERS ||--o{ REVIEWS : "userId"
    SERVICES ||--o{ REVIEWS : "serviceId"
    MASTERS ||--o{ REVIEWS : "masterId"

    USERS ||--o{ TOPUPTRANSACTIONS : "userId"
    MASTERS ||--o{ QUALIFICATIONREQUESTS : "masterId"
```

## DFD_User_MatheeBookingSystem

```mermaid
flowchart LR
    U[Пользователь]
    M[Мастер]
    MOD[Модератор]
    A[Администратор]

    P1((P1 Авторизация и регистрация))
    P2((P2 Управление услугами))
    P3((P3 Запись и очередь))
    P4((P4 Отзывы))
    P5((P5 Баланс и пополнения))
    P6((P6 Управление мастерами и квалификацией))

    D1[(D1 users, roles)]
    D2[(D2 services, collections, servicecategories, servicemasters)]
    D3[(D3 appointments)]
    D4[(D4 reviews)]
    D5[(D5 topuptransactions)]
    D6[(D6 masters, qualificationrequests)]

    U --> P1
    M --> P1
    MOD --> P1
    A --> P1
    P1 <--> D1

    U --> P2
    MOD --> P2
    A --> P2
    P2 <--> D2

    U --> P3
    M --> P3
    P3 <--> D3
    P3 <--> D1
    P3 <--> D2

    U --> P4
    P4 <--> D4
    P4 <--> D2

    U --> P5
    P5 <--> D5
    P5 <--> D1

    M --> P6
    MOD --> P6
    A --> P6
    P6 <--> D6
    P6 <--> D1
```

## Class_User_MatheeBookingSystem

```mermaid
classDiagram
    class AppDbContext {
        +DbSet~Role~ Roles
        +DbSet~User~ Users
        +DbSet~Service~ Services
        +DbSet~Master~ Masters
        +DbSet~Appointment~ Appointments
        +DbSet~Review~ Reviews
        +DbSet~TopUpTransaction~ TopUpTransactions
        +DbSet~QualificationRequest~ QualificationRequests
    }

    class Role {+int Id +string Name}
    class User {+int Id +string FullName +string Login +decimal Balance +int RoleId}
    class Service {+int Id +string Name +decimal Price +int DurationMinutes +DateTime LastModifiedAt}
    class Master {+int Id +int UserId +string QualificationLevel +int ExperienceYears +string Specialty}
    class Appointment {+int Id +int UserId +int ServiceId +int MasterId +DateTime AppointmentDate +int QueueNumber +string Status}
    class Review {+int Id +int UserId +int ServiceId +int MasterId +int Rating +string Comment}
    class TopUpTransaction {+int Id +int UserId +decimal Amount +string CardMask +DateTime CreatedAt}
    class QualificationRequest {+int Id +int MasterId +string RequestText +string Status +DateTime CreatedAt}

    class AuthController
    class ServiceController
    class AppointmentController
    class ReviewController
    class UserController
    class MasterController
    class DateTimeHelper
    class SessionManager

    Role "1" --> "*" User
    User "1" --> "0..1" Master
    User "1" --> "*" Appointment
    User "1" --> "*" Review
    User "1" --> "*" TopUpTransaction

    Service "1" --> "*" Appointment
    Service "1" --> "*" Review
    Master "1" --> "*" Appointment
    Master "1" --> "*" Review
    Master "1" --> "*" QualificationRequest

    AuthController --> AppDbContext
    ServiceController --> AppDbContext
    ServiceController --> DateTimeHelper
    AppointmentController --> AppDbContext
    ReviewController --> AppDbContext
    UserController --> AppDbContext
    MasterController --> AppDbContext
    SessionManager --> User
```
