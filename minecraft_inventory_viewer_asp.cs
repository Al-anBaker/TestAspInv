// ASP.NET CORE MINECRAFT INVENTORY VIEWER – WITH SKIN RENDERING, ENCHANT COLORS, MODEL SUBFOLDERS, AND INVENTORY EDITING
// Program.cs
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using fNbt;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();

app.MapPost("/upload", async (HttpRequest request) =>
{
    var file = request.Form.Files[0];
    using var ms = new MemoryStream();
    await file.CopyToAsync(ms);
    ms.Position = 0;

    var nbt = new NbtFile();
    nbt.LoadFromStream(ms, NbtCompression.AutoDetect);
    var root = nbt.RootTag;

    List<object> Parse(string key)
    {
        var list = new List<object>();
        if (!root.Contains(key)) return list;
        foreach (NbtCompound i in root[key] as NbtList)
        {
            list.Add(new
            {
                id = i["id"].StringValue,
                count = i["Count"].ByteValue,
                slot = i["Slot"].ByteValue,
                tag = i.Contains("tag") ? i["tag"].ToString() : null
            });
        }
        return list;
    }

    return Results.Json(new
    {
        inventory = Parse("Inventory"),
        ender = Parse("EnderItems")
    });
});

app.Run();

/* wwwroot/index.html */
<!DOCTYPE html>
<html>
<head>
<meta charset="utf-8">
<title>Minecraft Inventory Viewer</title>
<link rel="stylesheet" href="style.css">
</head>
<body>
<h1>Minecraft Inventory Viewer</h1>
<input type="file" id="file">
<div class="player">
  <img id="skin" src="" />
</div>
<div class="inventory">
  <div id="armor" class="column"></div>
  <div>
    <div id="main" class="grid"></div>
    <div id="hotbar" class="grid"></div>
  </div>
</div>
<h2>Ender Chest</h2>
<div id="ender" class="grid"></div>
<div id="tooltip" class="tooltip"></div>
<script src="app.js"></script>
</body>
</html>

/* wwwroot/style.css */
body{background:#111;color:#eee;font-family:Arial}
.grid{display:grid;grid-template-columns:repeat(9,40px);gap:4px;background:#222;padding:10px}
.column{display:grid;grid-template-rows:repeat(4,40px);gap:4px}
.slot{width:40px;height:40px;background:#333;position:relative}
.slot img{width:100%;height:100%;image-rendering:pixelated}
.tooltip{position:fixed;background:#100010;border:1px solid #2a0a2a;color:#fff;font-size:12px;padding:6px;pointer-events:none;display:none;z-index:999}
.ench{color:#a0a0ff}
.player img{width:64px;height:128px;image-rendering:pixelated}

/* wwwroot/app.js */
const S={main:27,hotbar:9,ender:27,armor:4}
for(const k in S){const e=document.getElementById(k);for(let i=0;i<S[k];i++){const s=document.createElement('div');s.className='slot';s.onclick=()=>removeItem(s);e.appendChild(s)}}
const tip=document.getElementById('tooltip')
let inventoryData=[]

document.getElementById('file').onchange=async e=>{
 const fd=new FormData();fd.append('file',e.target.files[0])
 const r=await fetch('/upload',{method:'POST',body:fd});
 const j=await r.json();inventoryData=j.inventory
 clear();place(j.inventory,'main','hotbar','armor');place(j.ender,'ender')
}

function clear(){document.querySelectorAll('.slot').forEach(s=>s.innerHTML='')}

function iconUrls(id){const b=id.replace('minecraft:','');return[
 `https://raw.githubusercontent.com/InventivetalentDev/minecraft-assets/1.20.4/assets/minecraft/textures/item/${b}/${b}.png`,
 `https://raw.githubusercontent.com/InventivetalentDev/minecraft-assets/1.20.4/assets/minecraft/textures/item/${b}.png`,
 `https://raw.githubusercontent.com/InventivetalentDev/minecraft-assets/1.20.4/assets/minecraft/textures/block/${b}.png`,
 `https://raw.githubusercontent.com/InventivetalentDev/minecraft-assets/1.20.4/assets/minecraft/textures/entity/${b}.png`
]}

function place(items,...targets){
 items.forEach(i=>{
  let t=targets[0],idx=i.slot
  if(t==='main'&&idx>8)idx-=9;else if(t==='armor'&&idx>=100)idx=103-idx;else if(t==='hotbar'&&idx<9){}else return
  const s=document.getElementById(t).children[idx]
  const img=new Image();const u=iconUrls(i.id);let x=0
  img.onerror=()=>{if(++x<u.length)img.src=u[x]};img.src=u[0]
  s.appendChild(img)
  s.onmousemove=e=>showTip(e,i)
  s.onmouseleave=()=>tip.style.display='none'
 })
}

function showTip(e,i){
 tip.style.display='block';tip.style.left=e.pageX+8+'px';tip.style.top=e.pageY-8+'px'
 let html=`<b>${i.id}</b>`
 if(i.tag&&i.tag.includes('Enchantments'))html+=`<div class='ench'>Enchanted</div>`
 tip.innerHTML=html
}

function removeItem(slot){slot.innerHTML=''}

// ADD ITEM SYSTEM (DEBUG)
document.addEventListener('keydown',e=>{
 if(e.key==='a'){
  const s=document.getElementById('hotbar').children[0]
  const img=new Image();img.src=iconUrls('minecraft:diamond')[0];s.appendChild(img)
 }
})

// SKIN RENDER (UUID BASED)
function loadSkin(uuid){document.getElementById('skin').src=`https://crafatar.com/renders/body/${uuid}`}

/* WINDOWS SINGLE FILE BUILD
   dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
*/
