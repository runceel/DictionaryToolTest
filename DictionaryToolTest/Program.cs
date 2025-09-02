using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using System.ComponentModel;

var configuration = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .Build();

var aoaiClient = new AzureOpenAIClient(
    new(configuration["Endpoint"]!),
    new AzureCliCredential());

var chatClient = aoaiClient.GetChatClient("gpt-5")
    .AsIChatClient()
    .AsBuilder()
    .UseFunctionInvocation()
    .Build();
var dict = new DictionaryTool();

AITool findWords = AIFunctionFactory.Create(dict.FindWords);

List<ChatMessage> messages = [
    new ChatMessage(ChatRole.System, $"""
        ユーザーから提供された文章を日常的な文章に書き換えてください。
        単語の中には社内用語が含まれている場合があるので、社内用語を日常語に書き換えてください。
        置き換える単語の意味について調べるためには {findWords.Name} を使用してください。
        このツールで出てこない単語以外については置き換え行わないでください。
        """),
    new(ChatRole.User, """
        今日はバナナの申請を行う予定だが、AAAの申請を先にしないといけないので、AAAの承認者にコンタクトを取らないといけない。
        """)];

var response = await chatClient.GetResponseAsync(
    messages,
    options: new()
    {
        ToolMode = ChatToolMode.Auto,
        Tools = [findWords],
    });
Console.WriteLine(response.Text);

class DictionaryTool
{
    private WordMapping[] mappings = [
        new("バナナ", "社内レンタルPC", "出張などでPCを持ち出す際に使用するレンタルPC。標準ソフトがセットアップされている。"),
        new("AAA", "海外出張申請", ""),
    ];

    [Description("""
        単語の意味について検索をします。検索は部分一致で行われます。

        ページング（skip/take）の目安:
        - skip: 先頭からスキップする件数
        - take: 取得する最大件数（デフォルト 10）
        返却件数が take と同数だった場合、続きのデータが存在する可能性があります。
        目的の言葉が見つからない場合は、skip を skip + take に更新して続きのデータを再取得してください。

        例:
        1) 初回: skip=0, take=5 → 返却件数=5（=take）
           次回: skip=5, take=5 で続き（6〜10件目）を取得

        2) 初回: skip=10, take=3 → 返却件数=2（<take）
           終端に到達した可能性が高いため、追加の取得は不要
        """)]
    public IEnumerable<WordMapping> FindWords(
        [Description("探したい単語 (部分一致)")]
        string word,
        [Description("スキップする件数")]
        int skip = 0,
        [Description("取得する件数(デフォルト値 10)")]
        int take = 10)
    {
        Console.WriteLine($"検索中: {word}");
        return mappings
            .Where(m => m.Word.Contains(word))
            .Skip(skip)
            .Take(take);
    }

}

public record WordMapping(
    [Description("元の単語")]
    string Word,
    [Description("日常語")]
    string DailyWord,
    [Description("備考")]
    string Note);

