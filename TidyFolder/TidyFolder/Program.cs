using TidyFolder;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var app = TidyFolderApp.Create();
return await app.RunAsync(args);
