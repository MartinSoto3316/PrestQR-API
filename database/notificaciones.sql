-- =====================================================================
-- PrestQR · Notificaciones push (incremento 4)
-- Ejecutar UNA vez sobre la base de datos existente (Neon o local), después de schema.sql.
-- Es seguro volver a ejecutarlo: solo crea lo que falta.
-- =====================================================================

BEGIN;

-- Cada celular (navegador) donde el alumno activó las notificaciones.
-- endpoint es la URL única que da el servicio push (Google, Apple, Mozilla, Microsoft).
CREATE TABLE IF NOT EXISTS public.suscripciones_push (
    id          serial       PRIMARY KEY,
    alumno_id   integer      NOT NULL REFERENCES public.alumnos (id) ON DELETE CASCADE,
    endpoint    text         NOT NULL UNIQUE,
    p256dh      varchar(200) NOT NULL,
    auth        varchar(100) NOT NULL,
    creada_en   timestamptz  NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_suscripciones_push_alumno ON public.suscripciones_push (alumno_id);

-- Historial de avisos que ve el alumno en la pestaña "Notificaciones".
CREATE TABLE IF NOT EXISTS public.notificaciones (
    id           serial       PRIMARY KEY,
    alumno_id    integer      NOT NULL REFERENCES public.alumnos (id) ON DELETE CASCADE,
    prestamo_id  integer      REFERENCES public.prestamos (id) ON DELETE CASCADE,
    tipo         varchar(20)  NOT NULL,
    titulo       varchar(100) NOT NULL,
    cuerpo       varchar(300) NOT NULL,
    leida        boolean      NOT NULL DEFAULT false,
    creada_en    timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT ck_notificacion_tipo CHECK (tipo IN ('registrado', 'recordatorio', 'vencido', 'devuelto'))
);

CREATE INDEX IF NOT EXISTS ix_notificaciones_alumno ON public.notificaciones (alumno_id, creada_en DESC);

-- El recordatorio y el aviso de vencido se envían UNA sola vez por préstamo,
-- aunque el disparador diario (cron) se ejecute varias veces.
CREATE UNIQUE INDEX IF NOT EXISTS uq_notificacion_aviso_unico
    ON public.notificaciones (prestamo_id, tipo)
    WHERE tipo IN ('recordatorio', 'vencido');

COMMIT;
