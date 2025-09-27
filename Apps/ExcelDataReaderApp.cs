
using System.Data;
using Microsoft.VisualBasic;

/// <summary>
/// Represents the main application view for reading and displaying user data from an Excel or CSV file.
/// </summary>
[App(icon: Icons.Sheet)]
public class ExcelDataReaderApp : ViewBase
{
    /// <summary>
    /// Represents a user record with personal and professional details.
    /// </summary>
    public record User
    {
        /// <summary>
        /// Gets or sets the user's ID.
        /// </summary>
        public string ID { get; set; }
        /// <summary>
        /// Gets or sets the user's name.
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// Gets or sets the user's email address.
        /// </summary>
        public string Email { get; set; }
        /// <summary>
        /// Gets or sets the user's phone number.
        /// </summary>
        public string PhoneNumber { get; set; }
        /// <summary>
        /// Gets or sets the user's address.
        /// </summary>
        public string Address { get; set; }
        /// <summary>
        /// Gets or sets the user's gender.
        /// </summary>
        public string Gender { get; set; }
        /// <summary>
        /// Gets or sets the user's department.
        /// </summary>
        public string Department { get; set; }
        /// <summary>
        /// Gets or sets the user's level or position.
        /// </summary>
        public string Level { get; set; }
    }

    /// <summary>
    /// Gets or sets the file path for the data source.
    /// </summary>
    public string filePath { get; set; }
    /// <summary>
    /// Gets or sets the master list of users loaded from the file.
    /// </summary>
    public List<User> Users { get; set; } = new();
    /// <summary>
    /// Initializes the file path and creates a sample CSV file if it doesn't exist.
    /// </summary>
    public void InitialFilePath()
    {
        var rootDirectory = Directory.GetCurrentDirectory();
        filePath = System.IO.Path.Combine(rootDirectory, "Manpower.csv");
        // check if the file is existing or not
        if (!File.Exists(filePath))
        {
            CreateSampleCsvFile(filePath);
        }
        Console.WriteLine($"Source File is existing at: {filePath}");
    }
    /// <summary>
    /// Creates a sample CSV file with headers and one data row for development and debugging.
    /// </summary>
    /// <param name="path">The file path where the sample CSV will be created.</param>
    private void CreateSampleCsvFile(string path)
    {
        var sampleData = "ID,Name,Email,Phone Number,Address,Gender,Department,Level\n" +
                        "EMP001,John Doe,john@email.com,123456789,123 Main St,Male,IT,Staff";
        File.WriteAllText(path, sampleData);
    }
    /// <summary>
    /// Reads user data from the specified file (CSV or Excel) and returns it as a list of User objects.
    /// </summary>
    /// <param name="filePath">The path to the data file.</param>
    /// <returns>A list of users read from the file.</returns>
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
    /// <summary>
    /// Paginates the list of users for display.
    /// </summary>
    /// <param name="page">The current page number (1-based).</param>
    /// <param name="totalItem">The number of items to display per page.</param>
    /// <returns>A tuple containing the total number of pages and the list of users for the current page.</returns>
    private (int, List<User>) PaginationValue(int page, int totalItem)
    {
        if (Users == null || Users.Count == 0)
            return (0, new List<User>());
        var totalPage = (int)Math.Ceiling((double)Users.Count / totalItem);
        // Ensure page is within valid bounds
        page = (page >= 1) ? page : 1;
        page = (page <= totalPage) ? page : totalPage;
        // Return the total pages and the subset of users for the requested page
        return (totalPage, Users.Skip((page - 1) * totalItem).Take(totalItem).ToList());

    }

    /// <summary>
    /// Builds the user interface for the application.
    /// </summary>
    /// <returns>The UI component to be rendered.</returns>
    public override object? Build()
    {
        // State to trigger the data import process.
        var isImport = UseState(false);
        // State to trigger the deletion of the displayed data.
        var isDeleteTable = UseState(false);
        // State to hold the list of users currently displayed on the screen.
        var users = UseState(new List<User>());
        // Service for displaying toast notifications.
        var client = UseService<IClientProvider>();
        // State for the current page number in the pagination.
        var page = UseState(0);
        // State for the total number of pages.
        var totalPage = UseState(0); ;


        // Effect hook that runs when 'isImport' state changes to true.
        UseEffect(() =>
        {
            if (isImport.Value)
            {
                // If users are already loaded in memory, just paginate and display them.
                if (Users?.Count > 0)
                {
                    (totalPage.Value, users.Value) = PaginationValue(1, 20);
                    client.Toast($"Import from local variable successfully", "Information");
                }
                else // Otherwise, load users from the file.
                {
                    InitialFilePath();
                    Users = ReadUserFromFileDefault(filePath);
                    if (Users != null)
                    {
                        Console.WriteLine("read file successfull");
                        (totalPage.Value, users.Value) = PaginationValue(1, 20);
                        client.Toast($"Import from file successfully", "Information");
                    }
                }
                isImport.Set(false); // Reset the trigger.
            }
        }, isImport);

        // Effect hook that runs when 'isDeleteTable' state changes to true.
        UseEffect(() =>
       {
           if (isDeleteTable.Value)
           {
               users.Value = new List<User>(); // Clear the displayed users.
               totalPage.Value = 0;
               page.Value = 0;
               isDeleteTable.Set(false); // Reset the trigger.
           }
       }, isDeleteTable);

        // Effect hook that runs when the 'page' state changes.
        UseEffect(() =>
        {
            // Recalculate and update the displayed users for the new page.
            (totalPage.Value, users.Value) = PaginationValue(page.Value, 20);
        }, page);

        // Defines the UI layout.
        return Layout.Vertical(
            // Top row with action buttons.
            Layout.Horizontal().Align(Align.Right) |
            Layout.Horizontal(Text.H2("This is the example for Nuget exceldatareader")).Align(Align.Left)|
            // Button to trigger data import.
            new Button("Import", _ =>
            {
                isImport.Set(true);
            })
            // Button to clear the displayed data.
            | new Button("Delete", _ =>
            {
                isDeleteTable.Set(true);
            }).Destructive()

        )
        // Main content area.
        | Layout.Vertical(
            // Conditionally render the table or a message if no data is present.
            users?.Value.Count > 0 ?
                 // Card containing the user table and pagination.
                 new Card(
                Layout.Vertical()
                    // Display the users in a table.
                    | users?.Value.ToTable().Width(Size.Full())
                    // Pagination control.
                    | new Pagination(page.Value, totalPage.Value, newPage => page.Set(newPage.Value))

            ).Title("Employee List").Width(Size.Full()) : Text.Label("No employee")
            );
    }
}

