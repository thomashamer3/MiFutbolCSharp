using System.ComponentModel;

namespace MiFutbolC.Domain.Enums;

public enum TipoMovimiento
{
    [Description("Ingreso")] Ingreso = 0,

    [Description("Gasto")] Gasto = 1
}

/// <summary>Mismos códigos que financiamiento.c (0..7).</summary>
public enum CategoriaFinanciera
{
    [Description("Transporte")] Transporte = 0,

    [Description("Equipamiento")] Equipamiento = 1,

    [Description("Cuotas")] Cuotas = 2,

    [Description("Torneos")] Torneos = 3,

    [Description("Arbitraje")] Arbitraje = 4,

    [Description("Canchas")] Canchas = 5,

    [Description("Medicina")] Medicina = 6,

    [Description("Otros")] Otros = 7
}

public enum NivelAlertaPresupuesto
{
    [Description("Sin límite")] SinLimite,

    [Description("Dentro del límite")] Ok,

    [Description("Aviso")] Aviso,

    [Description("Cerca del límite")] Cerca,

    [Description("Límite excedido")] Excedido
}
