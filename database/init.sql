CREATE EXTENSION IF NOT EXISTS pgcrypto SCHEMA public;

DELETE FROM users WHERE username IN ('admin', 'manager', 'reader');

INSERT INTO users (username, password_hash, role) VALUES
('admin',   crypt('admin123',   gen_salt('bf', 11)), 'admin'),
('manager', crypt('manager123', gen_salt('bf', 11)), 'manager'),
('reader',  crypt('reader123',  gen_salt('bf', 11)), 'reader');

SELECT username, left(password_hash, 7) AS prefix, length(password_hash) AS len, role
FROM users;


CREATE OR REPLACE FUNCTION generate_driver_id()
RETURNS TRIGGER AS $$
DECLARE
    new_id TEXT;
    exists_flag BOOLEAN;
BEGIN
    IF NEW.id IS NOT NULL AND NEW.id <> '' THEN
        RETURN NEW;
    END IF;

    LOOP
        new_id := encode(gen_random_bytes(9), 'base64');
        new_id := replace(new_id, '/', 'A');
        new_id := replace(new_id, '+', 'B');
        new_id := replace(new_id, '=', 'C');
        new_id := substr(new_id, 1, 12);

        SELECT EXISTS(SELECT 1 FROM drivers WHERE id = new_id) INTO exists_flag;
        EXIT WHEN NOT exists_flag;
    END LOOP;

    NEW.id := new_id;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_drivers_generate_id ON drivers;
CREATE TRIGGER trg_drivers_generate_id
BEFORE INSERT ON drivers
FOR EACH ROW
EXECUTE FUNCTION generate_driver_id();


CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at := NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_drivers_set_updated_at ON drivers;
CREATE TRIGGER trg_drivers_set_updated_at
BEFORE UPDATE ON drivers
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

ALTER TABLE drivers ALTER COLUMN created_at SET DEFAULT NOW();
ALTER TABLE drivers ALTER COLUMN updated_at SET DEFAULT NOW();
ALTER TABLE drivers ALTER COLUMN passport_photo_check SET DEFAULT FALSE;
ALTER TABLE drivers ALTER COLUMN snils_check SET DEFAULT FALSE;
ALTER TABLE drivers ALTER COLUMN driver_license_photo_check SET DEFAULT FALSE;

DO $$
DECLARE
    names TEXT[] := ARRAY[
        'Иванов Иван Иванович',
        'Петров Сергей Алексеевич',
        'Сидоров Дмитрий Владимирович',
        'Кузнецов Андрей Николаевич',
        'Смирнов Алексей Викторович',
        'Попов Максим Олегович',
        'Волков Артём Денисович',
        'Морозов Роман Игоревич',
        'Новиков Егор Павлович',
        'Фёдоров Кирилл Александрович',
        'Михайлов Никита Сергеевич',
        'Белов Антон Евгеньевич',
        'Тарасов Виктор Михайлович',
        'Комаров Илья Романович',
        'Орлов Станислав Юрьевич'
    ];
    cities TEXT[] := ARRAY[
        'Москва', 'Санкт-Петербург', 'Казань', 'Новосибирск',
        'Екатеринбург', 'Нижний Новгород', 'Самара', 'Краснодар'
    ];
    types TEXT[] := ARRAY[
        'Парковый',
        'Парковый самозанятый (ПСМЗ)'
    ];
    i INT;
    gen_id TEXT;
    gen_phone TEXT;
BEGIN
    FOR i IN 1..array_length(names, 1) LOOP
        
        gen_id := substr(translate(encode(gen_random_bytes(12), 'base64'), '/+=', 'ABC'), 1, 12);

        
        gen_phone := '+79' || lpad(((i * 13791357) % 1000000000)::text, 9, '0');

        INSERT INTO drivers (
            id, full_name, phone, city, employment_type,
            passport_photo_check, snils_check, driver_license_photo_check
        )
        VALUES (
            gen_id,
            names[i],
            gen_phone,
            cities[1 + (i % array_length(cities, 1))],
            types[1 + (i % 2)],
            (i % 2 = 0),      
            (i % 3 = 0),      
            (i % 4 <> 0)      
        )
        ON CONFLICT (phone) DO NOTHING;
    END LOOP;
END $$;