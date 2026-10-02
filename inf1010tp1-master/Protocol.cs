using System.Text;
public static class Protocol
{
    public static async Task<string?> ReadLine(StreamReader reader)
    {
        var text=new StringBuilder();var one=new char[1];
        while(await reader.ReadAsync(one,0,1)>0) {
            if(one[0]=='\n')return text.ToString().TrimEnd('\r');
            if(text.Length>=65536)throw new InvalidDataException("Message trop long.");
            text.Append(one[0]);
        }
        return text.Length==0?null:throw new InvalidDataException("Message incomplet.");
    }
}
