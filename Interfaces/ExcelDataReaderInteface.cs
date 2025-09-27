interface IExcelDataReader
{
    Task GetDataSetFromFile();
    Task ConvertDataSetToType();
    Task CheckFormatFile();
}