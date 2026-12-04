using MySqlConnector;

namespace AnalisisOpiniones.Infrastructure.Cargas;

public class CargaFacts
{
    public async Task EjecutarAsync(string cadena)
    {
        await using var conexion = new MySqlConnection(cadena);
        await conexion.OpenAsync();

        var consulta = """
            insert into opiniones_clientes.opiniones
            (
                id_producto,
                id_cliente,
                id_fecha,
                id_fuente,
                id_sentimiento,
                id_evento,
                comentario,
                calificacion,
                satisfaccion,
                origen_registro,
                id_origen
            )
            select
                p.id_producto,
                c.id_cliente,
                f.id_fecha,
                fu.id_fuente,
                s.id_sentimiento,
                (
                    select min(id_evento)
                    from opiniones_clientes.eventos
                    where nombre = 'Sin evento'
                ),
                d.comentario,
                d.calificacion,
                d.satisfaccion,
                d.origen,
                d.id_origen
            from (
                select
                    'encuestas' as origen,
                    cast(idopinion as char(50)) as id_origen,
                    idcliente,
                    idproducto,
                    fecha,
                    trim(fuente) as fuente,
                    coalesce(nullif(trim(clasificacion), ''), 'Sin clasificar') as sentimiento,
                    comentario,
                    null as calificacion,
                    puntajesatisfaccion as satisfaccion
                from analisisopiniones.opiniones_encuestas

                union all

                select
                    'redes sociales',
                    idcomment,
                    idcliente,
                    idproducto,
                    fecha,
                    trim(fuente),
                    'Sin clasificar',
                    comentario,
                    null,
                    null
                from analisisopiniones.comentarios_redes

                union all

                select
                    'resenas web',
                    idreview,
                    idcliente,
                    idproducto,
                    fecha,
                    'Resenas web',
                    'Sin clasificar',
                    comentario,
                    rating,
                    null
                from analisisopiniones.resenas_web
            ) as d

            inner join opiniones_clientes.productos p
                on p.id_producto = d.idproducto

            left join opiniones_clientes.clientes c
                on c.id_cliente = d.idcliente

            inner join opiniones_clientes.fechas f
                on f.fecha = d.fecha

            inner join opiniones_clientes.fuentes fu
                on fu.nombre = d.fuente

            inner join opiniones_clientes.sentimientos s
                on s.nombre = d.sentimiento

            where (d.idcliente is null or c.id_cliente is not null)

            and not exists (
                select 1
                from opiniones_clientes.opiniones o
                where o.origen_registro = d.origen
                and o.id_origen = d.id_origen
            )
            """;

        await using var transaccion = await conexion.BeginTransactionAsync();

        await using var comando = new MySqlCommand(
            consulta, conexion, transaccion);

        var nuevos = await comando.ExecuteNonQueryAsync();

        await transaccion.CommitAsync();

        await using var totalComando = new MySqlCommand(
            "select count(*) from opiniones_clientes.opiniones", conexion);

        var total = await totalComando.ExecuteScalarAsync();

        Console.WriteLine("====================================");
        Console.WriteLine("CARGA DE FACTS DATA WAREHOUSE");
        Console.WriteLine("====================================");
        Console.WriteLine($"Nuevos registros: {nuevos}");
        Console.WriteLine($"Total de opiniones: {total}");
        Console.WriteLine("Carga completada correctamente");
    }
}
