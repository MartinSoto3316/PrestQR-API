-- =====================================================================
-- PrestQR · El nombre de cada persona vive solo en usuarios
-- Ejecutar UNA vez, después de admin-perfil.sql (y antes de seed.sql en una base nueva).
-- Es seguro volver a ejecutarlo: si alumnos.nombre ya no existe, solo reemplaza las funciones.
--
-- Antes: usuarios.nombre (admins) y alumnos.nombre (alumnos) → el mismo dato en dos columnas.
-- Después: usuarios.nombre es obligatorio para todos y alumnos solo guarda lo propio del alumno
-- (matrícula y carrera).
--
-- La firma de fn_crear_alumno y fn_actualizar_alumno NO cambia: la API las llama igual.
-- =====================================================================

BEGIN;

DO $$
BEGIN
    IF EXISTS (SELECT 1
                 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'alumnos' AND column_name = 'nombre') THEN

        -- 1. Copia el nombre de cada alumno a su usuario.
        UPDATE public.usuarios u
           SET nombre = a.nombre
          FROM public.alumnos a
         WHERE a.usuario_id = u.id;

        -- 2. Ya no hace falta en alumnos.
        ALTER TABLE public.alumnos DROP COLUMN nombre;
    END IF;
END;
$$;

-- 3. Un admin creado antes de admin-perfil.sql no tiene nombre: se usa la parte del correo antes de la @
--    para poder exigir NOT NULL. Cámbialo después con:
--    UPDATE public.usuarios SET nombre = 'Nombre Apellido' WHERE email = '...';
UPDATE public.usuarios
   SET nombre = split_part(email, '@', 1)
 WHERE nombre IS NULL OR btrim(nombre) = '';

ALTER TABLE public.usuarios ALTER COLUMN nombre SET NOT NULL;

-- 4. Las funciones de alumnos ahora escriben el nombre en usuarios.
CREATE OR REPLACE FUNCTION public.fn_crear_alumno(p_email text, p_password_hash text, p_matricula text, p_nombre text, p_carrera text)
 RETURNS integer
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_usuario_id integer;
    v_alumno_id  integer;
BEGIN
    INSERT INTO public.usuarios (email, password_hash, rol, nombre)
    VALUES (p_email, p_password_hash, 'alumno', p_nombre)
    RETURNING id INTO v_usuario_id;

    INSERT INTO public.alumnos (usuario_id, matricula, carrera)
    VALUES (v_usuario_id, p_matricula, p_carrera)
    RETURNING id INTO v_alumno_id;

    RETURN v_alumno_id;
END;
$function$;

CREATE OR REPLACE FUNCTION public.fn_actualizar_alumno(p_alumno_id integer, p_email text, p_matricula text, p_nombre text, p_carrera text)
 RETURNS void
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_usuario_id integer;
BEGIN
    UPDATE public.alumnos
       SET matricula = p_matricula,
           carrera   = p_carrera
     WHERE id = p_alumno_id
    RETURNING usuario_id INTO v_usuario_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'El alumno % no existe.', p_alumno_id USING ERRCODE = 'PQ404';
    END IF;

    UPDATE public.usuarios
       SET email  = p_email,
           nombre = p_nombre
     WHERE id = v_usuario_id;
END;
$function$;

COMMIT;
