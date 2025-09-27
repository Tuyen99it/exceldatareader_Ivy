
using System.Data;
using System.IO;
using Microsoft.VisualBasic;

[App(icon: Icons.Sheet)]
public class ExcelDataReaderApp : ViewBase
{
    public record User
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string Address { get; set; }
        public string Gender { get; set; }
        public string Department { get; set; }
        public string Level { get; set; }
    }

    private List<User> ReadUserFromFileDefault(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            Console.WriteLine("Source File direction can not null");
            return new List<User>();
        }
        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            // Create a reader based on the file extension (.csv or other Excel formats)
            using var reader = string.Equals(System.IO.Path.GetExtension(filePath), ".csv", StringComparison.OrdinalIgnoreCase) ? ExcelReaderFactory.CreateCsvReader(stream) : ExcelReaderFactory.CreateReader(stream);
            var result = reader.AsDataSet(new ExcelDataSetConfiguration()
            {
                ConfigureDataTable = (_) => new ExcelDataTableConfiguration()
                {
                    UseHeaderRow = true // Treat the first row as column headers
                }
            });
            // Convert the first DataTable in the DataSet to a List<User>
            List<User> userList = result?.Tables[0].AsEnumerable().Select(row => new User
            {
                ID = row.Field<string>("ID"),
                Name = row.Field<string>("Name"),
                Email = row.Field<string>("Email"),
                PhoneNumber = row.Field<string>("Phone Number"),
                Address = row.Field<string>("Address"),
                Gender = row.Field<string>("Gender"),
                Department = row.Field<string>("Department"),
                Level = row.Field<string>("Level"),

            }).ToList();
            if (userList == null)
            {
                Console.WriteLine($"There is no file content");
                return null;
            }
            return userList;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        return new List<User>();
    }

    public override object? Build()
    {
        var FilePath = System.IO.Path.Combine(Directory.GetCurrentDirectory(), "Manpower.csv");
        var filePath = UseState(FilePath);
        var users = UseState(() => new List<User>());
        var isImport = UseState(false);
        var isDelete = UseState(false);


        Console.WriteLine(filePath.Value);
        var client = UseService<IClientProvider>();
        UseEffect(() =>
        {
            if (isImport.Value)
            {
                Console.WriteLine("Came to import");
                try
                {
                    Console.WriteLine("Came to try");
                    using var stream = new FileStream(filePath.Value, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var reader = string.Equals(System.IO.Path.GetExtension(filePath.Value), ".csv", StringComparison.OrdinalIgnoreCase) ?
                    ExcelReaderFactory.CreateCsvReader(stream) : ExcelReaderFactory.CreateReader(stream);
                    var result = reader.AsDataSet(new ExcelDataSetConfiguration()
                    {
                        ConfigureDataTable = (_) => new ExcelDataTableConfiguration()
                        {
                            UseHeaderRow = true
                        }
                    });
                     Console.WriteLine("Came to Convert");
                    // update 
                    users.Value = result.Tables[0].AsEnumerable().Select(u => new User
                    {
                        ID = u.Field<string>("ID"),
                        Name = u.Field<string>("Name"),
                        Email = u.Field<string>("Email"),
                        PhoneNumber = u.Field<string>("Phone Number"),
                        Address = u.Field<string>("Address"),
                        Gender = u.Field<string>("Gender"),
                        Department = u.Field<string>("Department"),
                        Level = u.Field<string>("Level")


                    }).ToList();
                    isImport.Set(false);

                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
            }

        }, isImport, filePath, users);
        return Layout.Vertical(
            Layout.Horizontal().Align(Align.Right) |
            Layout.Horizontal(Text.H2("This is the example for Nuget exceldatareader")).Align(Align.Left) |
            new Button("Import", _ =>
            {
                isImport.Set(true);
            })
            | new Button("Delete", _ =>
            {

            }).Destructive()

        );
        // | Layout.Vertical(
        //     users?.Value.Count > 0 ?
        //          new Card(
        //         Layout.Vertical()
        //             | users?.Value.ToTable().Width(Size.Full())
        //             | new Pagination(page.Value, totalPage.Value, newPage => page.Set(newPage.Value))

        //     ).Title("Employee List").Width(Size.Full()) : Text.Label("No employee")
        //     );
    }
}

