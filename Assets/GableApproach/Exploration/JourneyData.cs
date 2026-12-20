using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace VanTu.MP1 {
 public enum ContentStatus { Draft, Review, Approved }
 public enum ContentKind { Architecture, Function, Reflection, Worship }
 public sealed class JourneyPoint {
  public readonly string id;public readonly Vector3 position;public readonly string[] title,body;
  public readonly string source;
  public readonly ContentStatus status;
  public readonly bool mapMarker;
  public readonly ContentKind kind;
  public bool published=>status==ContentStatus.Approved;
  public JourneyPoint(string id,float x,float y,float h,string[] title,string[] body,
   string source="MP1Visit · mô tả quần thể do dự án tạo",ContentStatus status=ContentStatus.Approved,bool mapMarker=true,ContentKind kind=ContentKind.Architecture){
   this.id=id;position=new Vector3(x,h,y-148);this.title=title;this.body=body;
   this.source=source;this.status=status;this.mapMarker=mapMarker;this.kind=kind;
  }
 }
 public static class JourneyPlaces {
  public static readonly JourneyPoint[] All={
   new("gate",0,11.5f,.04f,new[]{"Qua tam quan","Through the gate","走过山门"},new[]{"Từ đây, trục sân dẫn về Đại Hùng Bảo Điện. Hãy đi chậm, nhìn các lớp mái rồi chọn một lối dạo hai bên sân.","The courtyard axis leads toward the main hall. Take your time, look at the layers of roofs, then choose a path beside the court.","庭院中轴通向大雄宝殿。放慢脚步，看看层叠的屋顶，再选择庭院两侧的小路。"}),
   new("welcome",-54.18f,26.42f,.475f,new[]{"Hiên đón khách","Welcome porch","迎客廊"},new[]{"Hiên là nơi dừng để định hướng. Khi nhìn về bảng, chọn Đọc sơ đồ hoặc chạm ký hiệu i trên bảng để tìm hiểu các địa điểm.","The porch is a place to get your bearings. Face the board and choose Read map or tap an i on the board to learn about a place.","可在廊下停一停，辨认方向。面向导览牌，选择查看导览图，或轻触牌上的 i 标记来了解各处。"},kind:ContentKind.Function),
   new("lotus",-40,80,.04f,new[]{"Bên hồ sen","Beside the lotus pond","莲池边"},new[]{"Dừng bên bờ đá hoặc chọn Ngắm hồ sen. Lối lát dẫn tiếp về gác chuông và hành lang Tây.","Pause by the stone bank or choose View the lotus pond. The paved path leads toward the bell pavilion and the west gallery.","可在石岸边停留，或选择观赏莲池。铺装小路通往钟阁与西侧长廊。"},kind:ContentKind.Reflection),
   new("gallery",-48,130.5f,.15f,new[]{"Bóng mát hành lang","Shade of the gallery","长廊荫下"},new[]{"Nhịp cột và mái che nối các khoảng sân. Thử quay nhìn dọc hành lang; từ đây bạn có thể tiếp tục tới sân phía sau đại điện.","Columns and sheltered bays connect the courtyards. Look along the gallery; the path continues toward the court behind the main hall.","柱列与廊顶连接着不同庭院。沿长廊望去，小路通向大殿后方的庭院。"}),
   new("hall",0,181.5f,3.64f,new[]{"Trong đại điện","Inside the main hall","大殿之中"},new[]{"Từ hiên, đi theo gian giữa về hậu điện. Ô đá rộng là chỗ dừng chắp tay nếu bạn muốn. Ô đá hẹp phía trước là chỗ quan sát gần. Hai lối bên dành cho khách đi tiếp.","From the porch, follow the central aisle toward the sanctuary. The wider stone inset marks where you can pause and join your palms. The narrower inset ahead is for a closer view. Continue along either side aisle.","从前廊沿中间通道走向后殿。较宽的嵌石处可停步合掌，前方较窄的一处可近观。参观可沿两侧通道继续。"},kind:ContentKind.Function),
   new("court",0,213,.04f,new[]{"Khoảng sân yên","A quiet courtyard","静谧庭院"},new[]{"Khoảng sân nối đại điện với Nhà Tổ. Dừng nghỉ, nhìn lại các tầng mái và chọn nơi bạn muốn quay lại. Chuyến dạo không có giới hạn thời gian.","This court links the main hall and ancestral hall. Rest, look back at the roofs and choose somewhere to revisit. There is no time limit.","这片庭院连接大殿与祖堂。歇一歇，回望层叠屋顶，再选择想重游的地方。游览没有时间限制。"},kind:ContentKind.Reflection),
   new("west-rest",-58.5f,147.7f,.485f,
    new[]{"Nhà nghỉ Tây","West rest pavilion","西侧休憩亭"},
    new[]{"Hai ghế dài nằm dưới mái che. Từ hàng ghế, nhìn qua sân lát về gác chuông. Lối dốc nối hiên với hành lang Tây.","Two long benches sit under the roof. From the seats, look across the paved court toward the bell pavilion. A ramp links the deck to the west gallery.","两张长椅设在亭顶下。从座位可以越过铺装庭院望向钟阁。坡道连接亭台与西侧长廊。"},
    "MP1Visit · west rest bell terrace",ContentStatus.Review,false,ContentKind.Function),
   new("east-rest",64.87f,146,.485f,
    new[]{"Nhà nghỉ Đông","East rest pavilion","东侧休憩亭"},
    new[]{"Ghế dài dựa vào vách gỗ ở phía ngoài. Mặt hiên mở về phía hành lang và khoảng xanh cạnh lối lên.","A long bench rests against the outer timber screen. The open side looks toward the gallery and the planted area beside the approach.","长椅靠在外侧木屏旁。亭子敞开的一侧面向长廊及入口旁的绿地。"},
    "MP1Visit · east rest pavilion",ContentStatus.Review,false,ContentKind.Function),
   new("main-hall-court",0,142,.025f,
    new[]{"Sân trước Đại Hùng Bảo Điện","Court before the main hall","大雄宝殿前庭"},
    new[]{"Từ trục giữa sân có thể nhìn rõ ba tầng mái. Hai lối bên nối các hành lang với sân; bậc giữa dẫn lên hiên chính điện.","From the court axis, all three roof tiers are visible. Side paths connect the galleries to the court, and the central steps lead to the main hall porch.","站在庭院中轴上，可以看清三层屋顶。两侧小路连接长廊与庭院，中央台阶通往大殿前廊。"},
    "MP1Visit · main court and S2",ContentStatus.Review,false),
   new("sanctuary-practice",0,190.55f,3.641f,
    new[]{"Khoảng đứng chiêm bái","Sanctuary standing area","礼敬停留区"},
    new[]{
     "Chắp tay hoặc xá tại ô đá rộng trước tượng Thích Ca. Khay bên trái dùng để dâng sen. Dải đá sát bệ đánh dấu ranh khu thờ.",
     "Join your palms or bow at the wide stone inset before Shakyamuni. The lotus tray is on your left. The stone strip marks the sanctuary boundary.",
     "可在释迦牟尼佛像前较宽的嵌石处合掌或鞠躬。献莲花的托盘在左侧，石带标示供奉区边界。"
    },
    "MP1Visit · hệ thờ Vân Tự; Cục Di sản văn hóa · Về bài trí đồ thờ trong di tích",ContentStatus.Approved,false,ContentKind.Worship)
  };
  public static int Index(string id)=>Array.FindIndex(All,p=>p.id==id);
 }
 [Serializable] public sealed class JourneyState {
  public int version=1;public string[] visited=Array.Empty<string>();public string target="gate";public bool guide=true,sound=true;
 }
 public sealed class JourneyStore {
  readonly string path;public bool Writable{get;private set;}=true;public string Status{get;private set;}="ready";
  public JourneyStore(string path){this.path=Path.GetFullPath(path);}
  public JourneyState Load(){
   if(!File.Exists(path))return new JourneyState();
   try{
    if(new FileInfo(path).Length>16384)throw new InvalidDataException();
    var value=JsonUtility.FromJson<JourneyState>(File.ReadAllText(path,new UTF8Encoding(false,true)));
    if(value==null||value.version!=1){Writable=false;Status="unsupported";return new JourneyState();}
    if(value.visited==null||value.visited.Any(id=>JourneyPlaces.Index(id)<0)||value.visited.Distinct().Count()!=value.visited.Length||JourneyPlaces.Index(value.target)<0)throw new InvalidDataException();
    return value;
   }catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is System.Text.DecoderFallbackException){Writable=false;Status="unavailable";return new JourneyState();}
  }
  public bool Save(JourneyState state){
   if(!Writable)return false;string tmp=path+".tmp";
   try{
    Directory.CreateDirectory(Path.GetDirectoryName(path));byte[] bytes=new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(state));
    using(var stream=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
    if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);Status="ready";return true;
   }catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){Status="unavailable";return false;}
   finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
  }
 }
}
