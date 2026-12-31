using UnityEngine;
using static UnityEngine.Mathf;

public partial class Belfry
{
    void World(){
        pan=Round(scroll);
        Backdrop();
        DrawBridge();
        DrawExits();
        DrawDepths();
        if(ContainsLoot&&!Has(R))DrawRelic();
        foreach(var m in mobs)DrawEnemy(m,0);
        DrawHero(0);
        DrawEffects(0);
        pan=0;
        Pic(shroud,0,0,960,540,ink);
        if(page!=Page.Game)return;
        Reliquary();
        Survey();
        if(counterWindow>0){
            Word(Bind("ПКМ   Контрудар","X   Контрудар"),56,61,195,17,ivory);
            Box(57,88,108*counterWindow/ReplyTime,2,gold);
        }else if(chain>0&&roll<=0){
            for(int i=0;i<3;i++)Gem(67+15*i,68,6,i<=cut?(cut==2?red:gold):iron);
        }
        if(titleTimer>0&&!InBattle){
            float fade=Clamp01(titleTimer*1.35f);
            Mid(names[R],42,28,A(ivory,fade));
            Box(413,87,134,1,A(gold,fade));
            Gem(480,87,5,A(gold,fade));
        }
        if(crossing>=0&&!arrived)return;
        string msg=Hint();
        if(msg==""&&notice>0)msg=note;
        if(msg!=""){
            float w=Min(882,Max(167,msg.Length*9+55));
            float b=477+Round(4*Max(0,1-notice*6))*(notice>0?1:0);
            Box(480-w/2,b-2,w,33,ink);
            Box(480-w/2,b-2,3,33,red);
            Mid(msg,b,17,ivory);
        }
    }
    void Reliquary(){
        // Each filled cell on the blade is one wound. The return stroke shows dodge recovery.
        int span=Hearts*17;
        Box(42,25,span+13,17,ink);Box(44,27,span+10,13,umber);
        Box(46,27,span+8,1,gold);Box(46,29,span+7,9,ink);
        for(int j=0;j<Hearts;j++){
            float a=51+17*j;
            Box(a,29,16,9,j<data.health?red:iron);
            Box(a,30,16,1,j<data.health?Dye(0xe17a52):umber);
            Box(a,35,16,3,j<data.health?rust:soot);
        }
        for(int j=0;j<8;j++){
            Box(54+span+j*2,25+j,2,17-2*j,ink);
            if(j<6)Box(54+span+j*2,27+j,2,13-2*j,j%2==0?gold:umber);
        }
        if(cool>0){
            Box(51,44,span,4,ink);Box(51,45,span*Clamp01(1-cool/RollCooldown),2,ivory);
        }
        // Pewter pilgrim flask and stoppers.
        Gem(35,34,23,ink);Gem(35,34,20,gold);Gem(35,34,17,soot);
        Box(28,14,14,10,ink);Box(30,13,10,6,umber);Box(30,13,10,2,gold);
        Box(27,20,16,3,gold);Box(29,23,12,8,soot);
        for(int i=0;i<FlaskLimit;i++){
            Box(27,39-(i+1)*6,16,5,i<data.flasks?red:iron);
            Box(27,39-(i+1)*6,16,1,i<data.flasks?Dye(0xd67a4d):umber);
        }
        Box(27,27,2,6,ivory);Box(32,42,7,2,gold);
        if(data.health<Hearts&&data.flasks>0)Word(Bind("Q","LB"),12,52,47,14,ivory,true);
    }
}
