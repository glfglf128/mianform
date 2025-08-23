using System;
using System.Data;
using System.IO;
using Xunit;
using ISITnetTool;

namespace Mianform.Tests
{
    public class CsvReaderTests
    {
        [Fact]
        public void ReadDataFromCSV_ParsesQuotedFields()
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "Name,Description\n\"Widget\",\"A widget, with comma\"");
                DataTable table = CsvReader.ReadDataFromCSV(path);
                Assert.Equal("A widget, with comma", table.Rows[0]["Description"]);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void ReadDataFromCSV_MissingFileThrows()
        {
            Assert.Throws<FileNotFoundException>(() => CsvReader.ReadDataFromCSV("missing.csv"));
        }

        [Fact]
        public void ReadDataFromCSV_UnbalancedQuotesThrows()
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "Name,Description\n\"Widget\",\"Unbalanced");
                Assert.Throws<InvalidDataException>(() => CsvReader.ReadDataFromCSV(path));
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
