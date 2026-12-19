using System;

public static class HarnessFixture {
    public static int Main(string[] args){
        if(args.Length!=1 || args[0]!="--list-models")return 1;
        Console.WriteLine("{\"models\":[{\"id\":\"local/one\"},{\"id\":\"hidden\",\"hidden\":true},{\"id\":\"local/two\"}]}");
        return 0;
    }
}
