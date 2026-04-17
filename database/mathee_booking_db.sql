-- Mathee Booking DB
-- Строка подключения для приложения:
-- Host=localhost;Port=5432;Database=mathee_booking_db;Username=postgres;Password=postgres

CREATE DATABASE mathee_booking_db;
\connect mathee_booking_db;

DROP TABLE IF EXISTS qualificationRequests CASCADE;
DROP TABLE IF EXISTS topUpTransactions CASCADE;
DROP TABLE IF EXISTS reviews CASCADE;
DROP TABLE IF EXISTS appointments CASCADE;
DROP TABLE IF EXISTS serviceMasters CASCADE;
DROP TABLE IF EXISTS masters CASCADE;
DROP TABLE IF EXISTS services CASCADE;
DROP TABLE IF EXISTS users CASCADE;
DROP TABLE IF EXISTS serviceCategories CASCADE;
DROP TABLE IF EXISTS collections CASCADE;
DROP TABLE IF EXISTS roles CASCADE;

CREATE TABLE roles (
    id SERIAL PRIMARY KEY,
    name VARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    fullName VARCHAR(150) NOT NULL,
    login VARCHAR(80) NOT NULL UNIQUE,
    password VARCHAR(120) NOT NULL,
    phone VARCHAR(30),
    email VARCHAR(120) UNIQUE,
    balance NUMERIC(12,2) NOT NULL DEFAULT 0,
    roleId INTEGER NOT NULL,
    CONSTRAINT fk_users_role FOREIGN KEY (roleId) REFERENCES roles(id)
);

CREATE TABLE collections (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE,
    description VARCHAR(500) NOT NULL
);

CREATE TABLE serviceCategories (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE,
    description VARCHAR(500) NOT NULL
);

CREATE TABLE services (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    description VARCHAR(2000) NOT NULL,
    price NUMERIC(12,2) NOT NULL,
    durationMinutes INTEGER NOT NULL,
    categoryId INTEGER NOT NULL,
    collectionId INTEGER NOT NULL,
    imagePath VARCHAR(500),
    lastModifiedAt TIMESTAMP NOT NULL,
    CONSTRAINT fk_services_category FOREIGN KEY (categoryId) REFERENCES serviceCategories(id),
    CONSTRAINT fk_services_collection FOREIGN KEY (collectionId) REFERENCES collections(id)
);

CREATE TABLE masters (
    id SERIAL PRIMARY KEY,
    userId INTEGER NOT NULL UNIQUE,
    qualificationLevel VARCHAR(100) NOT NULL,
    experienceYears INTEGER NOT NULL,
    specialty VARCHAR(200) NOT NULL,
    CONSTRAINT fk_masters_user FOREIGN KEY (userId) REFERENCES users(id)
);

CREATE TABLE serviceMasters (
    id SERIAL PRIMARY KEY,
    serviceId INTEGER NOT NULL,
    masterId INTEGER NOT NULL,
    CONSTRAINT uq_service_master UNIQUE (serviceId, masterId),
    CONSTRAINT fk_serviceMasters_service FOREIGN KEY (serviceId) REFERENCES services(id),
    CONSTRAINT fk_serviceMasters_master FOREIGN KEY (masterId) REFERENCES masters(id)
);

CREATE TABLE appointments (
    id SERIAL PRIMARY KEY,
    userId INTEGER NOT NULL,
    serviceId INTEGER NOT NULL,
    masterId INTEGER NOT NULL,
    appointmentDate TIMESTAMP NOT NULL,
    queueNumber INTEGER NOT NULL,
    status VARCHAR(60) NOT NULL,
    createdAt TIMESTAMP NOT NULL,
    CONSTRAINT fk_appointments_user FOREIGN KEY (userId) REFERENCES users(id),
    CONSTRAINT fk_appointments_service FOREIGN KEY (serviceId) REFERENCES services(id),
    CONSTRAINT fk_appointments_master FOREIGN KEY (masterId) REFERENCES masters(id)
);

CREATE TABLE reviews (
    id SERIAL PRIMARY KEY,
    userId INTEGER NOT NULL,
    serviceId INTEGER NOT NULL,
    masterId INTEGER NOT NULL,
    rating INTEGER NOT NULL CHECK (rating BETWEEN 1 AND 5),
    comment VARCHAR(1000) NOT NULL,
    createdAt TIMESTAMP NOT NULL,
    CONSTRAINT fk_reviews_user FOREIGN KEY (userId) REFERENCES users(id),
    CONSTRAINT fk_reviews_service FOREIGN KEY (serviceId) REFERENCES services(id),
    CONSTRAINT fk_reviews_master FOREIGN KEY (masterId) REFERENCES masters(id)
);

CREATE TABLE topUpTransactions (
    id SERIAL PRIMARY KEY,
    userId INTEGER NOT NULL,
    amount NUMERIC(12,2) NOT NULL CHECK (amount > 0),
    cardMask VARCHAR(30) NOT NULL,
    createdAt TIMESTAMP NOT NULL,
    CONSTRAINT fk_topup_user FOREIGN KEY (userId) REFERENCES users(id)
);

CREATE TABLE qualificationRequests (
    id SERIAL PRIMARY KEY,
    masterId INTEGER NOT NULL,
    requestText VARCHAR(2000) NOT NULL,
    status VARCHAR(60) NOT NULL,
    createdAt TIMESTAMP NOT NULL,
    CONSTRAINT fk_qualification_master FOREIGN KEY (masterId) REFERENCES masters(id)
);

INSERT INTO roles (name) VALUES
('User'),
('Moderator'),
('Admin'),
('Master');

INSERT INTO collections (name, description) VALUES
('Anime', 'Коллекция аниме образов'),
('Games', 'Коллекция игровых образов'),
('Fantasy', 'Фэнтези коллекция'),
('Classic', 'Классическая коллекция'),
('Steampunk', 'Стимпанк коллекция'),
('SciFi', 'Научная фантастика'),
('Retro', 'Ретро коллекция'),
('Art', 'Художественные образы'),
('Modern', 'Современные образы'),
('Premium', 'Премиальные услуги');

INSERT INTO serviceCategories (name, description) VALUES
('Кастом', 'Индивидуальная кастомизация'),
('Косплей', 'Образы и косплей-проекты');

INSERT INTO users (fullName, login, password, phone, email, balance, roleId) VALUES
('Мария Иванова', 'user1', '1234', '+79001111111', 'user1@mail.ru', 1800, 1),
('Игорь Смирнов', 'user2', '1234', '+79001111112', 'user2@mail.ru', 900, 1),
('Ольга Петрова', 'moderator1', '1234', '+79001111113', 'moderator1@mail.ru', 1200, 2),
('Дмитрий Волков', 'master1', '1234', '+79001111114', 'master1@mail.ru', 700, 4),
('Анна Орлова', 'master2', '1234', '+79001111115', 'master2@mail.ru', 2400, 4),
('Сергей Белый', 'admin1', '1234', '+79001111116', 'admin1@mail.ru', 3500, 3),
('Екатерина Лебедева', 'user3', '1234', '+79001111117', 'user3@mail.ru', 400, 1),
('Павел Новиков', 'user4', '1234', '+79001111118', 'user4@mail.ru', 2200, 1),
('Наталья Крылова', 'user5', '1234', '+79001111119', 'user5@mail.ru', 1450, 1),
('Максим Зорин', 'master3', '1234', '+79001111120', 'master3@mail.ru', 880, 4),
('Елена Романова', 'moderator2', '1234', '+79001111121', 'moderator2@mail.ru', 1330, 2),
('Артем Савин', 'user6', '1234', '+79001111122', 'user6@mail.ru', 560, 1);

INSERT INTO masters (userId, qualificationLevel, experienceYears, specialty) VALUES
(4, 'Middle', 4, 'Кастом аксессуары'),
(5, 'Senior', 7, 'Косплей костюмы'),
(10, 'Middle+', 5, 'Покраска и детали');

INSERT INTO services (name, description, price, durationMinutes, categoryId, collectionId, imagePath, lastModifiedAt) VALUES
('Кастом маска Oni', 'Индивидуальная маска в японском стиле', 4500, 180, 1, 1, 'Assets/Images/service-oni.png', NOW()),
('Косплей меч', 'Реквизит меча из игры', 3800, 140, 2, 2, 'Assets/Images/service-sword.png', NOW()),
('Покраска шлема', 'Глубокая покраска с эффектами', 3200, 120, 1, 5, 'Assets/Images/service-helmet.png', NOW()),
('Костюм mage set', 'Пошив полного костюма мага', 9800, 360, 2, 3, 'Assets/Images/service-mage.png', NOW()),
('Световые элементы', 'Монтаж LED-подсветки в костюм', 4100, 160, 1, 6, 'Assets/Images/service-led.png', NOW()),
('Ретро куртка', 'Кастом куртка в стиле ретро', 2900, 110, 1, 7, 'Assets/Images/service-jacket.png', NOW()),
('Броня персонажа', 'Сборка облегченной брони', 8700, 300, 2, 2, 'Assets/Images/service-armor.png', NOW()),
('Принт на ткани', 'Сублимационный принт с эффектом металлик', 2600, 90, 1, 9, 'Assets/Images/service-print.png', NOW()),
('Премиум косплей набор', 'Полный премиум комплект', 12800, 420, 2, 10, 'Assets/Images/service-premium.png', NOW()),
('Фэнтези посох', 'Посох с ручной росписью', 5100, 210, 2, 3, 'Assets/Images/service-staff.png', NOW()),
('Арт-парик', 'Сложная укладка и окрашивание парика', 3600, 130, 2, 8, 'Assets/Images/service-wig.png', NOW()),
('Чехол с кастомом', 'Декор и гравировка аксессуара', 1700, 70, 1, 4, 'Assets/Images/service-case.png', NOW());

INSERT INTO serviceMasters (serviceId, masterId) VALUES
(1, 1),
(2, 2),
(3, 3),
(4, 2),
(5, 1),
(6, 1),
(7, 3),
(8, 1),
(9, 2),
(10, 3),
(11, 2),
(12, 1);

INSERT INTO appointments (userId, serviceId, masterId, appointmentDate, queueNumber, status, createdAt) VALUES
(1, 1, 1, NOW() + INTERVAL '2 days', 1, 'Создана', NOW() - INTERVAL '1 day'),
(2, 2, 2, NOW() + INTERVAL '3 days', 1, 'Создана', NOW() - INTERVAL '2 days'),
(7, 3, 3, NOW() + INTERVAL '3 days', 2, 'Создана', NOW() - INTERVAL '2 days'),
(8, 4, 2, NOW() + INTERVAL '4 days', 1, 'Создана', NOW() - INTERVAL '1 day'),
(9, 5, 1, NOW() + INTERVAL '5 days', 1, 'Создана', NOW() - INTERVAL '3 days'),
(12, 6, 1, NOW() + INTERVAL '6 days', 1, 'Создана', NOW() - INTERVAL '4 days'),
(1, 7, 3, NOW() + INTERVAL '7 days', 1, 'Создана', NOW() - INTERVAL '1 day'),
(2, 8, 1, NOW() + INTERVAL '8 days', 1, 'Создана', NOW() - INTERVAL '2 hours'),
(7, 9, 2, NOW() + INTERVAL '9 days', 1, 'Создана', NOW() - INTERVAL '8 hours'),
(8, 10, 3, NOW() + INTERVAL '10 days', 1, 'Создана', NOW() - INTERVAL '7 hours');

INSERT INTO reviews (userId, serviceId, masterId, rating, comment, createdAt) VALUES
(1, 1, 1, 5, 'Отличная работа, всё очень аккуратно.', NOW() - INTERVAL '15 days'),
(2, 2, 2, 4, 'Качественно, но хотелось быстрее.', NOW() - INTERVAL '14 days'),
(7, 3, 3, 5, 'Очень доволен результатом.', NOW() - INTERVAL '13 days'),
(8, 4, 2, 5, 'Идеально под мой образ.', NOW() - INTERVAL '12 days'),
(9, 5, 1, 4, 'Хороший сервис и вежливый мастер.', NOW() - INTERVAL '11 days'),
(12, 6, 1, 5, 'Сделали даже лучше ожиданий.', NOW() - INTERVAL '10 days'),
(1, 7, 3, 4, 'Классно, но чуть задержали.', NOW() - INTERVAL '9 days'),
(2, 8, 1, 5, 'Рекомендую!', NOW() - INTERVAL '8 days'),
(7, 9, 2, 5, 'Премиум уровень, супер.', NOW() - INTERVAL '7 days'),
(8, 10, 3, 4, 'Очень хороший подход к деталям.', NOW() - INTERVAL '6 days');

INSERT INTO topUpTransactions (userId, amount, cardMask, createdAt) VALUES
(1, 500, '**** **** **** 1001', NOW() - INTERVAL '20 days'),
(2, 700, '**** **** **** 1002', NOW() - INTERVAL '19 days'),
(7, 350, '**** **** **** 1003', NOW() - INTERVAL '18 days'),
(8, 900, '**** **** **** 1004', NOW() - INTERVAL '17 days'),
(9, 600, '**** **** **** 1005', NOW() - INTERVAL '16 days'),
(12, 450, '**** **** **** 1006', NOW() - INTERVAL '15 days'),
(1, 1200, '**** **** **** 1007', NOW() - INTERVAL '14 days'),
(2, 300, '**** **** **** 1008', NOW() - INTERVAL '13 days'),
(7, 500, '**** **** **** 1009', NOW() - INTERVAL '12 days'),
(8, 1100, '**** **** **** 1010', NOW() - INTERVAL '11 days');

INSERT INTO qualificationRequests (masterId, requestText, status, createdAt) VALUES
(1, 'Прошу повышение до уровня Middle+ по кастом аксессуарам.', 'На рассмотрении', NOW() - INTERVAL '10 days'),
(2, 'Хочу пройти внутреннюю аттестацию на Lead.', 'Одобрено', NOW() - INTERVAL '9 days'),
(3, 'Прошу допуск к премиум-проектам.', 'На рассмотрении', NOW() - INTERVAL '8 days'),
(1, 'Готов защитить портфолио для повышения.', 'Отклонено', NOW() - INTERVAL '7 days'),
(3, 'Прошу пересмотр квалификации после обучения.', 'На рассмотрении', NOW() - INTERVAL '6 days');
