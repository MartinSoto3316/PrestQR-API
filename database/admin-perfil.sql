-- =====================================================================
-- PrestQR · Perfil del administrador
-- Ejecutar UNA vez sobre la base de datos existente (Neon o local), después de schema.sql
-- y antes de seed.sql. Es seguro volver a ejecutarlo: solo crea lo que falta.
--
-- Agrega el nombre del administrador y la función para darlo de alta.
-- Los administradores NO se crean desde la app (no hay endpoint): se crean aquí, a mano.
--
-- Uso:
--   1. dotnet fsi scripts/generar-hash.fsx "ContraseñaSegura"
--   2. SELECT public.fn_crear_admin('encargado@escuela.edu.mx', '<hash del paso 1>', 'Nombre Apellido');
-- =====================================================================

BEGIN;

-- Aquí se crea como opcional; nombre-en-usuarios.sql lo vuelve obligatorio y mueve ahí el nombre de los alumnos.
ALTER TABLE public.usuarios ADD COLUMN IF NOT EXISTS nombre varchar(100);

CREATE OR REPLACE FUNCTION public.fn_crear_admin(
    p_email         varchar,
    p_password_hash varchar,
    p_nombre        varchar
) RETURNS integer
LANGUAGE plpgsql
AS $$
DECLARE
    v_email varchar := lower(btrim(p_email));
    v_id    integer;
BEGIN
    IF v_email IS NULL OR v_email = '' THEN
        RAISE EXCEPTION 'El email del administrador es obligatorio.';
    END IF;

    IF p_nombre IS NULL OR btrim(p_nombre) = '' THEN
        RAISE EXCEPTION 'El nombre del administrador es obligatorio.';
    END IF;

    -- Evita guardar la contraseña en texto plano por error: tiene que ser un hash BCrypt.
    IF p_password_hash IS NULL OR p_password_hash !~ '^\$2[aby]\$' THEN
        RAISE EXCEPTION 'password_hash debe ser un hash BCrypt (genéralo con scripts/generar-hash.fsx).';
    END IF;

    IF EXISTS (SELECT 1 FROM public.usuarios WHERE lower(email) = v_email) THEN
        RAISE EXCEPTION 'Ya existe un usuario con el email %.', v_email;
    END IF;

    INSERT INTO public.usuarios (email, password_hash, rol, activo, nombre)
    VALUES (v_email, p_password_hash, 'admin', true, btrim(p_nombre))
    RETURNING id INTO v_id;

    RETURN v_id;
END;
$$;

COMMIT;
