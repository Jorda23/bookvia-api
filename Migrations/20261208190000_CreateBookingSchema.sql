CREATE EXTENSION IF NOT EXISTS btree_gist;

CREATE TABLE IF NOT EXISTS services (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  name text NOT NULL,
  description text,
  duration_minutes integer NOT NULL DEFAULT 60 CHECK (duration_minutes BETWEEN 15 AND 480),
  price numeric(10,2) NOT NULL DEFAULT 0 CHECK (price >= 0),
  deposit_percent integer NOT NULL DEFAULT 20 CHECK (deposit_percent BETWEEN 0 AND 100),
  active boolean NOT NULL DEFAULT true,
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS business_hours (
  day_of_week integer PRIMARY KEY CHECK (day_of_week BETWEEN 0 AND 6),
  open_time time NOT NULL DEFAULT '09:00',
  close_time time NOT NULL DEFAULT '18:00',
  closed boolean NOT NULL DEFAULT false
);

CREATE TABLE IF NOT EXISTS appointments (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  service_id uuid NOT NULL REFERENCES services(id) ON DELETE RESTRICT,
  customer_name text NOT NULL,
  customer_email text NOT NULL,
  customer_phone text NOT NULL,
  starts_at timestamptz NOT NULL,
  ends_at timestamptz NOT NULL,
  status text NOT NULL DEFAULT 'pending'
    CHECK (status IN ('pending','confirmed','cancelled','completed')),
  deposit_amount numeric(10,2) NOT NULL DEFAULT 0 CHECK (deposit_amount >= 0),
  deposit_paid boolean NOT NULL DEFAULT false,
  notes text,
  reminder_sent_at timestamptz,
  created_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT appointments_no_overlap
    EXCLUDE USING gist (tstzrange(starts_at, ends_at) WITH &&)
    WHERE (status IN ('pending','confirmed'))
);

CREATE INDEX IF NOT EXISTS appointments_starts_at_idx ON appointments (starts_at);
CREATE INDEX IF NOT EXISTS appointments_status_idx ON appointments (status);

INSERT INTO business_hours (day_of_week, open_time, close_time, closed) VALUES
  (0, '09:00', '18:00', true),
  (1, '09:00', '18:00', false),
  (2, '09:00', '18:00', false),
  (3, '09:00', '18:00', false),
  (4, '09:00', '18:00', false),
  (5, '09:00', '18:00', false),
  (6, '09:00', '14:00', false)
ON CONFLICT (day_of_week) DO NOTHING;

INSERT INTO services (name, description, duration_minutes, price, deposit_percent)
SELECT seed.name, seed.description, seed.duration_minutes, seed.price, seed.deposit_percent
FROM (VALUES
  ('Consulta inicial', 'Primera visita de evaluación.', 30, 35.00, 20),
  ('Sesión completa', 'Sesion individual completa.', 60, 60.00, 20),
  ('Taller grupal', 'Sesion grupal practica.', 90, 25.00, 20)
) AS seed(name, description, duration_minutes, price, deposit_percent)
WHERE NOT EXISTS (SELECT 1 FROM services existing WHERE existing.name = seed.name);