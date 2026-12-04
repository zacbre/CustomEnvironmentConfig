namespace CustomEnvironmentConfig.Tests.Configuration
{
    public class MissingItemsClass
    {
        public string? Item { get; set; }

        public bool Bool { get; set; }

        public int Int { get; set; }

        public TestEnum Enum { get; set; }

        public MissingItemsSubClass? SubItem { get; set; }
    }

    public class MissingItemsSubClass
    {
        public string? Item { get; set; }

        public int Int { get; set; }
    }
}
