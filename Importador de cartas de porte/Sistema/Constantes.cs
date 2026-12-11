namespace CS_Importador_de_cartas_de_porte
{
    internal static class Constantes
    {
        // Tipos de movimientos
        internal const char MovimientoTipoEntrada = 'E';
        internal const char MovimientoTipoSalida = 'S';

        // Identificación de cartas de porte
        internal const string ArchivosPatronBusqueda = "cpe-?????-???????*.pdf";
        internal const string ArchivosSufijoAnulada = "anulada.pdf";
        internal const string CartaPorteVersion1TextoInicio = "\nCarta de Porte Electrónica\n";
        internal const string CartaPorteVersion_2_3_4_5_6_7_TextoInicio = "\nFecha: ";
        internal const string CartaPorteVersion_3_4_5_6_Texto = "\nN° CPE:\nAutomotor";
        internal const string CartaPorteVersion_3_Texto = "Localidad:\n";
        internal const string CartaPorteVersion_4_Texto = "Grano / especie:";
        internal const string CartaPorteVersion_5_6_Texto = "Campaña:";
        internal const string CartaPorteVersion_5_Texto = "Es un campo: Dirección:";
        internal const string CartaPorteVersion_7_Texto = "Grano / especie: Tipo:";

    }
}