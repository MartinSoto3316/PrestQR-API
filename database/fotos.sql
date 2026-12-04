-- =====================================================================
-- PrestQR · Fotos de equipos y de perfiles
-- Ejecutar UNA vez sobre la base de datos existente (Neon o local), después de nombre-en-usuarios.sql.
-- Es seguro volver a ejecutarlo: solo crea lo que falta.
--
-- Las fotos se guardan en PostgreSQL (bytea) porque el disco de Render gratis se borra en cada deploy.
-- La PWA las reduce y comprime antes de subirlas, así que cada una pesa decenas de KB:
--   foto      → hasta 800 px por lado (detalle)
--   miniatura → hasta 160 px por lado (listas)
-- Van en tablas aparte para que los listados de equipos y alumnos nunca carguen los bytes.
-- =====================================================================

BEGIN;

-- Una foto por equipo. Si el equipo se elimina, su foto también.
CREATE TABLE IF NOT EXISTS public.fotos_equipo (
    equipo_id       integer      PRIMARY KEY REFERENCES public.equipos (id) ON DELETE CASCADE,
    tipo_mime       varchar(20)  NOT NULL,
    contenido       bytea        NOT NULL,
    miniatura       bytea        NOT NULL,
    actualizada_en  timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT ck_fotos_equipo_tipo   CHECK (tipo_mime IN ('image/jpeg', 'image/png', 'image/webp')),
    CONSTRAINT ck_fotos_equipo_tamano CHECK (octet_length(contenido) <= 1048576 AND octet_length(miniatura) <= 262144)
);

-- Una foto de perfil por usuario (admin o alumno). La sube el propio usuario o, si es alumno, el admin.
CREATE TABLE IF NOT EXISTS public.fotos_usuario (
    usuario_id      integer      PRIMARY KEY REFERENCES public.usuarios (id) ON DELETE CASCADE,
    tipo_mime       varchar(20)  NOT NULL,
    contenido       bytea        NOT NULL,
    miniatura       bytea        NOT NULL,
    actualizada_en  timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT ck_fotos_usuario_tipo   CHECK (tipo_mime IN ('image/jpeg', 'image/png', 'image/webp')),
    CONSTRAINT ck_fotos_usuario_tamano CHECK (octet_length(contenido) <= 1048576 AND octet_length(miniatura) <= 262144)
);

COMMIT;
