// Genera un par de claves VAPID (curva P-256) para las notificaciones push.
// Se ejecuta UNA sola vez; si se cambian las claves, los celulares tienen que volver a activar las notificaciones.
// Uso: dotnet fsi generar-vapid.fsx
open System
open System.Security.Cryptography

let base64Url (bytes: byte[]) =
    Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')

let ecdsa =ECDsa.Create(ECCurve.NamedCurves.nistP256)
let parametros = ecdsa.ExportParameters(true)

// Clave pública sin comprimir: 0x04 + X + Y (65 bytes). Clave privada: D (32 bytes).
let publica = Array.concat [ [| 0x04uy |]; parametros.Q.X; parametros.Q.Y ]

printfn "Notificaciones__VapidClavePublica=%s" (base64Url publica)
printfn "Notificaciones__VapidClavePrivada=%s" (base64Url parametros.D)
printfn "Notificaciones__ClaveCron=%s" (base64Url (RandomNumberGenerator.GetBytes 32))
