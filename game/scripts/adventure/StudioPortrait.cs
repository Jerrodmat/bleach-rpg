using Godot;

namespace Adventure;

public partial class Studio
{
    readonly Control portraitTools=new(){MouseFilter=MouseFilterEnum.Ignore};
    readonly Control expressionBar=new(){MouseFilter=MouseFilterEnum.Ignore};
    readonly Button[] expressions=new Button[5];
    Control turnHint=null!;
    Node3D portraitHead=null!;
    bool armed;
    int selectedExpression;

    void ShowPortrait(){
        if(demo>=0 || previewHold>0)StopPreview();
        previewHold=0;
        displayAngle=Mathf.Wrap(displayAngle,-Mathf.Pi,Mathf.Pi);
        angle=.12f;
        zoom=form==3?2.48f:form==5||Style.Hair is 1 or 4 or 8 or 10?3.74f:4.12f;
    }

    void MakeExpressionBar(Control hint){
        turnHint=hint;
        Put(portraitTools,expressionBar,0,0,720,42);
        var plate=Put(expressionBar,new ColorRect{Color=Ink},0,0,720,42);
        Text(plate,"EXPRESSION",15,0,115,42,13,Gold);
        string[] labels=["Auto","Focus","Shout","Wince","Smirk"];
        var group=new ButtonGroup();
        for(int i=0;i<expressions.Length;i++){
            int index=i;
            var b=expressions[i]=Btn(expressionBar,labels[i],123+i*119,4,115,34,null);
            b.ToggleMode=true;
            b.ButtonGroup=group;
            b.Toggled+=pressed=>{if(pressed)selectedExpression=index;};
            b.AddThemeStyleboxOverride("pressed",Box(Gold,Gold));
            b.AddThemeStyleboxOverride("hover_pressed",Box(Ivory,Gold));
            b.AddThemeColorOverride("font_pressed_color",Ink);
            b.AddThemeColorOverride("font_hover_pressed_color",Ink);
            b.TooltipText=i==0?"Follow the character's movements.":"Preview this expression without saving it.";
        }
        expressions[0].ButtonPressed=true;
    }

    // Leave the saved look and gameplay actor alone. A change of hair or
    // complexion keeps the same expression for side-by-side comparison.
    void ShowExpressions(bool visible){
        if(visible!=expressionBar.Visible){
            expressionBar.Visible=visible;
            turnHint.Visible=!visible;
            if(!visible)expressions[0].ButtonPressed=true;
        }
        model.ExpressionPreview=visible?selectedExpression:0;
        model.Rig.WeaponSocket.Visible=armed&&!visible;
    }

    void FramePortrait(){
        // Aim between the skull and the bridge so a turn retains the nose
        // silhouette. Leave room above the eye line for the Hollow's horns.
        float weight=Mathf.SmoothStep(1.75f,form==3?2.46f:3.6f,displayZoom);
        if(weight<=0)return;
        var point=portraitHead.ToGlobal(new(0,0,form==3?-.155f:-.084f));
        var frame=new Vector3(point.X,point.Y+(form==3?.036f:-.033f),5);
        lens.Position=lens.Position.Lerp(frame,weight);
    }
}
