using System;
using System.Data;
using System.IO;
using Microsoft.VisualBasic.FileIO;

namespace ISITnetTool
{
    public static class CsvReader
    {
        public static DataTable ReadDataFromCSV(string filePath)
        {
            DataTable dataTable = new DataTable();
            try
            {
                using (TextFieldParser parser = new TextFieldParser(filePath))
                {
                    parser.SetDelimiters(",");
                    parser.HasFieldsEnclosedInQuotes = true;
                    parser.TrimWhiteSpace = true;

                    if (!parser.EndOfData)
                    {
                        string[]? columnNames = parser.ReadFields();
                        if (columnNames != null)
                        {
                            foreach (string columnName in columnNames)
                            {
                                dataTable.Columns.Add(columnName.Trim());
                            }
                        }
                    }

                    while (!parser.EndOfData)
                    {
                        string[]? fields = parser.ReadFields();
                        if (fields != null)
                        {
                            dataTable.Rows.Add(fields);
                        }
                    }
                }
            }
            catch (FileNotFoundException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Error reading CSV data.", ex);
            }
            return dataTable;
        }
    }
}
