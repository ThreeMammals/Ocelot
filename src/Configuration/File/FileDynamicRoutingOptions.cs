namespace Ocelot.Configuration.File;

public class FileDynamicRoutingOptions
{
    public string Router { get; set; }
    public FileDynamicRoutingUrlPathOptions UrlPath { get; set; }
}

public class FileDynamicRoutingUrlPathOptions
{
    public char? Delimiter { get; set; }
    public bool? IsHeaderManagement { get; set; }
    public int? Segments { get; set; }
}
