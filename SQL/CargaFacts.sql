alter table opiniones_clientes.opiniones
add column origen_registro varchar(30) not null,
add column id_origen varchar(50) not null,
add unique key uq_opinion_origen (origen_registro, id_origen);
