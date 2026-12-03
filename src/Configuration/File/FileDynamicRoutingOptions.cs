namespace Ocelot.Configuration.File;

public class FileDynamicRoutingOptions
{
    public FileDynamicRoutingOptions() { }
    public FileDynamicRoutingOptions(string router) => Router = router;

    public string Router { get; set; }
    public FileDynamicRoutingUrlPathOptions UrlPath { get; set; }
}

public class FileDynamicRoutingUrlPathOptions
{
    public char? Delimiter { get; set; }
    public bool? Headers { get; set; }
    public int? Segments { get; set; }
}
