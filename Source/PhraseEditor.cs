using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace LumiMeter {
sealed partial class Designer {
 Button reset;
 Label help;
 readonly Proof cards=new Proof{AutoScroll=true};
 internal readonly List<TextBox> sentences=new List<TextBox>();
 Button add;
 Font sentenceFont;
 void PhraseLayout(bool active){
  if(add==null){
   sentenceFont=F(13);
   Put(cards,264,296,620,142);
   add=ActionButton("＋ 添加短句",656,258,122,InsertPhrase,true);
   add.Height=U(29);
  }
  preview.Height=U(active?198:286);
  heading.Top=U(active?259:346);heading.Width=U(active?380:436);
  reset.Top=U(active?258:342);
  pattern.Visible=tokens.Visible=!active;
  cards.Visible=add.Visible=active;
  help.Text=T(active?"每框一句，按 Enter 添加下一句。每 7 秒轮换，空白短句会跳过。超出区域时自动缩小。":"留空可隐藏文字。内容超出区域时自动缩小，保留花括号变量即可更新读数。");
  if(!active)return;
  cards.SuspendLayout();
  foreach(var c in cards.Controls.Cast<Control>().ToArray())c.Dispose();
  sentences.Clear();
  foreach(var s in Meter.SplitLines(pattern.Text))NewSentence(s);
  if(sentences.Count==0)NewSentence("");
  ArrangeCards();
  cards.ResumeLayout();
 }
 void ArrangeCards(){
  cards.AutoScrollPosition=Point.Empty;
  int width=(cards.Width-U(10)-(sentences.Count>6?SystemInformation.VerticalScrollBarWidth+U(4):0))/2;
  for(int i=0;i<sentences.Count;i++){
   var row=sentences[i].Parent;
   row.Bounds=new Rectangle(i%2*(width+U(10)),U(48*(i/2)),width,U(41));
   row.Controls[0].Text=(i+1).ToString("00");
   sentences[i].AccessibleName=T("短句 ")+(i+1);
   sentences[i].Bounds=new Rectangle(U(35),(row.Height-sentences[i].PreferredHeight)/2,width-U(73),sentences[i].PreferredHeight);
   row.Controls[2].Bounds=new Rectangle(width-U(33),U(5),U(28),U(30));
   row.Controls[2].AccessibleName=T("删除短句 ")+(i+1);
  }
  add.Enabled=sentences.Count<256;
 }
 void SyncSentences(){
  var values=sentences.Select(t=>t.Text.Trim()).Where(t=>t.Length!=0).ToArray();
  pattern.Text=values.Length==0?"":"\n"+String.Join("\n",values);
 }
 internal void InsertPhrase(){
  var box=sentences.FirstOrDefault(t=>String.IsNullOrWhiteSpace(t.Text));
  if(box==null){
   if(!add.Enabled)return;
   box=NewSentence("");ArrangeCards();
  }
  cards.ScrollControlIntoView(box.Parent);box.Focus();
 }
 internal void RemovePhrase(TextBox box){
  if(sentences.Count==1){box.Clear();box.Focus();return;}
  sentences.Remove(box);box.Parent.Dispose();ArrangeCards();SyncSentences();
 }
 TextBox NewSentence(string value){
  var card=new Proof{BackColor=sidebar};
  var number=new Label{ForeColor=brand,TextAlign=ContentAlignment.MiddleCenter,Bounds=new Rectangle(U(4),U(2),U(29),U(37))};
  var box=new TextBox{Text=value,MaxLength=Math.Max(240,value.Length),BorderStyle=BorderStyle.None,Font=sentenceFont,BackColor=sidebar,ForeColor=navy};
  var remove=new Button{Text="×",Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat,ForeColor=grey,BackColor=sidebar,TabStop=true};
  remove.FlatAppearance.BorderSize=0;remove.FlatAppearance.MouseOverBackColor=selectedFill;
  card.Controls.AddRange(new Control[]{number,box,remove});cards.Controls.Add(card);sentences.Add(box);
  Desktop.Curve(card,U(11));Desktop.Curve(remove,U(9));
  card.Paint+=(o,e)=>{
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   Desktop.Card(e.Graphics,1,1,card.Width-2,card.Height-2,U(10),sidebar,box.Focused?brand:line);
  };
  box.GotFocus+=(o,e)=>card.Invalidate();box.LostFocus+=(o,e)=>card.Invalidate();
  box.TextChanged+=(o,e)=>SyncSentences();
  box.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;InsertPhrase();}};
  remove.Click+=(o,e)=>RemovePhrase(box);
  return box;
 }
}
}
