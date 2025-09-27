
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


    private (int, List<User>) PaginationValue(int page, int totalItem, List<User> users)
    {
        if (users == null || users.Count == 0)
            return (0, new List<User>());
        var totalPage = (int)Math.Ceiling((double)users.Count / totalItem);
        // Ensure page is within valid bounds
        page = (page >= 1) ? page : 1;
        page = (page <= totalPage) ? page : totalPage;
        // Return the total pages and the subset of users for the requested page
        return (totalPage, users.Skip((page - 1) * totalItem).Take(totalItem).ToList());

    }

    public override object? Build()
    {
        var FilePath = System.IO.Path.Combine(Directory.GetCurrentDirectory(), "Manpower.csv");
        var filePath = UseState(FilePath);
        var users = UseState(() => new List<User>());
        var displayUsers = UseState(() => new List<User>());
        var isImport = UseState(false);
        var isDelete = UseState(false);
        var page = UseState(0);
        var totalPage = UseState(0); ;

        Console.WriteLine(filePath.Value);
        var client = UseService<IClientProvider>();
        UseEffect(() =>
        {
            client.Toast("Come to users change", "Notification");
            (totalPage.Value, displayUsers.Value) = PaginationValue(page.Value, 20, users.Value);
        }, users, totalPage, page);
        UseEffect(() =>
        {
            if (isImport.Value)
            {
                try
                {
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
                    (totalPage.Value, displayUsers.Value) = PaginationValue(page.Value, 20, users.Value);
                    foreach (var item in displayUsers.Value)
                    {
                        Console.WriteLine("User: " + item.Name);
                    }
                    isImport.Set(false);
                    client.Toast("Import successfull", "Notification");

                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
            }



        }, isImport, filePath);
        return Layout.Vertical(
            Layout.Horizontal().Align(Align.Right) |
            Layout.Horizontal(Text.H2("This is the example for Nuget exceldatareader")).Align(Align.Left) |
            new Button("Import", _ =>
            {
                isImport.Set(true);
            })
            | new Button("Delete", _ =>
            {
                isDelete.Set(true);
            }).Destructive()

        )
        | Layout.Vertical(
            displayUsers?.Value.Count > 0 ?
                 new Card(
                Layout.Vertical()
                    | displayUsers?.Value.ToTable().Width(Size.Full())
           | new Pagination(page.Value, totalPage.Value, newPage => page.Set(newPage.Value))

            ).Title("Employee List").Width(Size.Full()) : Text.Label("No employee")
            );
    }
}

