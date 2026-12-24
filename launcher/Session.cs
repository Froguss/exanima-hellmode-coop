using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;

namespace HellMode {
    internal sealed class Member {
        internal long Actor, Character;
        internal int Id;
        internal string Name;
        internal bool HasFocus=true,HasVitals=true;
        internal float Life, Endurance, Focus, Capacity;
        internal string Key {get{return Id.ToString("X8")+"-"+Name;}}
        static float Unit(float v){return Math.Max(0f,Math.Min(1f,v));}
        internal bool Update(float max,float health,float stamina,float focus,float cap){
            if(!(max>0.0001f && max<100 && health>=-100 && health<=max*2 && stamina>=-100 && stamina<=max*2)) return false;
            HasFocus=focus>=-2 && focus<=2 && cap>=-2 && cap<=2;
            if(!HasFocus){focus=0;cap=0;}
            // Same two boundaries as the native vitality meter. The portion
            // past Life is injury. Only the gap up to Life can regenerate.
            Life=health>0.01f ? Unit(health/max) : 0f;
            Endurance=Math.Min(Life,Unit(stamina/max));
            Focus=Unit(focus);
            Capacity=Math.Max(Focus,Unit(cap));
            return true;
        }
    }

    internal sealed class Session {
        const int Player=0x4f0830, Motile=0x31b4c8, Sim=0x302038, Character=0x311de8;
        static readonly char[] NameTerminator = { '\0' };
        readonly IGameView link;
        readonly Team team;
        readonly long origin;
        readonly byte[] identity=new byte[0x128],vitals=new byte[0x10f0-0xd58];
        long sim,list,local,last;
        int count,localId;
        internal bool Combat,ResetPortraits;
        internal string Status="Waiting for world";
        internal readonly List<Member> Members=new List<Member>();
        internal Session(GameLink game,string folder)
            :this(game,game.Base,Team.ForGame(folder,game.Game.StartTime)){}
        internal Session(IGameView game,long imageBase,Team roster){
            link=game;origin=imageBase;team=roster;
        }
        long Q(long address){return link.Ptr(address);}
        int I(long address){return unchecked((int)Q(address));}
        long ActorChar(long a){
            if(a==0||Q(a)!=origin+Motile||Q(a+0x10e8)!=sim)return 0;
            long c=Q(a+0x10a0);
            return c!=0 && Q(c)==origin+Character ? c : 0;
        }
        void Reset(){
            ResetPortraits|=sim!=0;Status="Waiting for world";Members.Clear();Combat=false;local=0;sim=0;last=0;
        }
        internal void Step(long now, bool host) {
            ResetPortraits=false;
            long a=Q(origin+Player);
            if(a==0||Q(a)!=origin+Motile||I(origin+0x4995c0)!=4){Reset();return;}
            long world=Q(a+0x10e8);
            if(world==0||Q(world)!=origin+Sim){Reset();return;}
            int n=I(world+0x10c);
            long actors=Q(world+0x110);
            if(n<1||n>4096||actors==0||Q(actors-8)<n-1||Q(actors-8)>8191){Reset();return;}
            ResetPortraits=world!=sim||a!=local;
            bool changed=world!=sim||actors!=list||count!=n||a!=local;
            sim=world;list=actors;count=n;local=a;
            long hero=ActorChar(local);
            int id=hero==0?0:I(hero+0x124);
            if(!Team.Story(id)){Reset();Status="Waiting for player ID";return;}
            if(changed||id!=localId||now>=last){
                ResetPortraits|=localId!=id;
                localId=id;
                team.Refresh(host);
                Members.Clear();Status="No matching teammates";
                byte[] entries=new byte[8*n];
                if(!link.Read(list,entries)){Reset();return;}
                for(int i=0;i<n;i++){
                    long actor=BitConverter.ToInt64(entries,8*i);
                    if(actor==local)continue;
                    long c=ActorChar(actor);
                    if(c==0)continue;
                    int peer=I(c+0x124);
                    if(!team.Includes(id,peer)||Members.Exists(m=>m.Id==peer))continue;
                    if(!link.Read(c,identity)||BitConverter.ToInt64(identity,0)!=origin+Character||BitConverter.ToInt32(identity,0x124)!=peer)continue;
                    string name=Encoding.GetEncoding(1252).GetString(identity,12,16).Split(NameTerminator, 2)[0].Trim();
                    if(name.Length==0||name.Any(Char.IsControl))name=peer==Team.Host?"Host":"Teammate";
                    Members.Add(new Member{Actor=actor,Character=c,Id=peer,Name=name});
                }
                Members.Sort((x,y)=>{
                    int d=team.Priority(x.Id)-team.Priority(y.Id);
                    return d==0?x.Id.CompareTo(y.Id):d;
                });
                if(Members.Count>3)Members.RemoveRange(3,Members.Count-3);
                last=now+900;
            }
            Combat=(Q(local+0x12fe)&255)==1;
            for(int i=Members.Count-1;i>=0;i--){
                Member m=Members[i];
                if(ActorChar(m.Actor)!=m.Character||I(m.Character+0x124)!=m.Id){
                    Members.RemoveAt(i);last=now;continue;
                }
                // A validated teammate can load before their replicated meters.
                // Do not show zero health or stale bars while waiting for values.
                m.HasVitals=link.Read(m.Actor+0xd58,vitals)
                    &&BitConverter.ToInt64(vitals,0x10a0-0xd58)==m.Character
                    &&BitConverter.ToInt64(vitals,0x10e8-0xd58)==sim
                    &&m.Update(F(0x103c),F(0xd5c),F(0xd70),F(0xd74),F(0xd78));
            }
            if(Q(origin+Player)!=a||Q(world+0x110)!=list||Q(a+0x10e8)!=world)Reset();
        }
        float F(int offset){return BitConverter.ToSingle(vitals,offset-0xd58);}

        // A character's inventory can be moved. Follow the actual panel bounds.
        // Only consider the visible paper doll belonging to a known teammate.
        internal Member Inventory(Size window,out Rectangle region){
            region=Rectangle.Empty;
            if(Members.Count==0)return null;
            long gui=Q(origin+0x4997a0);
            int n=I(gui+0xa8);long windows=Q(gui+0xb0);
            if(gui==0||n<1||n>100||windows==0)return null;
            for(int i=n-1;i>=0;i--){
                long w=Q(windows+8*i);
                if(w==0|| (Q(w)!=origin+0x3174e8 && Q(w)!=origin+0x317a48))continue;
                long actor=Q(w+0x160);
                Member member=Members.Find(m=>m.Actor==actor);
                if(member==null)continue;
                long doll=Q(w+0x158);
                if(Q(doll)!=origin+0x317308||Q(doll+0x2e8)!=actor||Q(doll+0x2d0)!=member.Character)continue;
                int left=I(w+0x20),top=I(w+0x24),width=I(w+0x28),height=I(doll+0x2c);
                if(width<140||width>1200||height<200||height>1900||left<0||top<0||left+width>window.Width||top+height>window.Height)continue;
                int side=(int)Math.Round(height*0.174);
                region=new Rectangle(left+width/2+width/80-side/2,top+(int)Math.Round(height*0.216)-side/2,side,side);
                return member;
            }
            return null;
        }
    }
}
