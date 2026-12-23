// Run from the repository root after the two SchoolStudio passes.
import {readFileSync as read,writeFileSync} from 'node:fs'
const dir='game/scripts/adventure/'
const source=name=>read(dir+name+'Progress.cs','utf8')
const titles=new Map()
for (const file of ['BladeTitles','BowTitles','MaskTitles']) {
    for (const [,key,title,advanced] of source(file).matchAll(/\["([^"]+)"\]\s*=\s*\("([^"]+)",\s*(?:"([^"]+)"|null)\)/g))
        titles.set(key,{title,advanced})
}
const lights=new Map()
for(const [,key,path,border,shape,flight,tint] of source('SchoolLight').matchAll(/\["([^"]+)"\]=new\(AuraPath\.(\w+), AuraEdge\.(\w+), Mote\.(\w+), FlightPath\.(\w+),"(\w+)"\)/g))
    lights.set(key,{path,border,shape,flight,tint})
const races=['Soul Reaper','Quincy','Hollow','Fullbringer','Arrancar']
const rows=[]
let route=-1
for(const line of source('SchoolCatalog').split('\n')){
    if(line.trim()==='[')route++
    if(line.includes('new("')&&line.includes('Discipline.')){
        const key=line.split('"')[1]
        const info=titles.get(key)
        if(!info || !lights.has(key)) throw Error(key)
        const id=String(rows.length).padStart(3,'0')
        const image=stage=>'data:image/webp;base64,'+read('game/.godot/school-studio/'+stage+id+'.webp').toString('base64')
        const race=races[route-1]
        rows.push({key,race,...info,...lights.get(key),image:image('school'),
            first:['Soul Reaper','Quincy','Arrancar'].includes(race)?image('early'):null})
    }else if(line.includes('Shot("')||line.includes('Wave("')){
        const [,first,,last]=line.split('"')
        rows.at(-1).combo=first+' → '+last
    }
}
if(rows.length!==209||rows.some(r=>!r.race||!r.combo)||races.some((r,i)=>rows.filter(a=>a.race===r).length!==[69,40,26,27,47][i]))throw Error("School catalog changed")
const template=read('tests/SchoolArena/gallery.html','utf8')
writeFileSync('docs/release-gallery.html',template.replace('/*SCHOOLS*/[]',()=>JSON.stringify(rows)))
