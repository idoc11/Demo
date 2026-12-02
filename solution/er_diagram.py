from reportlab.pdfgen import canvas
from reportlab.lib.pagesizes import A3, landscape
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
import glob
f=glob.glob('/usr/share/fonts/**/DejaVuSans.ttf',recursive=True)[0]; fb=glob.glob('/usr/share/fonts/**/DejaVuSans-Bold.ttf',recursive=True)[0]
pdfmetrics.registerFont(TTFont('F',f)); pdfmetrics.registerFont(TTFont('FB',fb))
T={ # name:(x,y,[(col,flag)])
'customer_type':(40,700,[('customer_type_id','PK'),('type_name','')]),
'customer':(40,520,[('customer_id','PK'),('customer_name',''),('inn',''),('address',''),('phone',''),('customer_type_id','FK')]),
'order_status':(330,700,[('status_id','PK'),('status_name','')]),
'orders':(330,540,[('order_id','PK'),('customer_id','FK'),('order_date',''),('status_id','FK')]),
'order_item':(330,370,[('order_item_id','PK'),('order_id','FK'),('product_id','FK'),('quantity','')]),
'product_category':(620,700,[('category_id','PK'),('category_name','')]),
'product':(620,540,[('product_id','PK'),('product_name',''),('category_id','FK')]),
'product_price':(620,390,[('price_id','PK'),('product_id','FK,UQ'),('price','')]),
'product_discount':(620,270,[('discount_id','PK'),('product_id','FK,UQ'),('discount_percent','')]),
'specification':(910,540,[('specification_id','PK'),('product_id','FK'),('material_id','FK'),('qty','')]),
'material':(910,380,[('material_id','PK'),('material_name',''),('material_type_id','FK')]),
'material_type':(1190,380,[('material_type_id','PK'),('type_name','')]),
'material_price':(910,250,[('price_id','PK'),('material_id','FK,UQ'),('price','')]),
'material_discount':(910,130,[('discount_id','PK'),('material_id','FK,UQ'),('discount_percent','')]),
}
W,RH=230,18
R=[('customer','customer_type'),('orders','customer'),('orders','order_status'),('order_item','orders'),('order_item','product'),
   ('product','product_category'),('product_price','product'),('product_discount','product'),('specification','product'),
   ('specification','material'),('material','material_type'),('material_price','material'),('material_discount','material')]
c=canvas.Canvas('ER_diagram.pdf',pagesize=(1480,842)); PW,PH=1480,842
c.setFont('FB',16); c.drawString(40,PH-35,'ER-диаграмма: учёт производства и реализации продукции (3НФ)')
c.setFont('F',9); c.drawString(40,PH-50,'PK — первичный ключ, FK — внешний ключ, UQ — уникальность (связь 1:1). Связи: «многие (crow) → один».')
def box(n):
    x,y,cols=T[n]; h=RH*(len(cols)+1); return x,y-h,W,h
def mid(n,side):
    x,y,w,h=box(n); return {'l':(x,y+h/2),'r':(x+w,y+h/2),'t':(x+w/2,y+h),'b':(x+w/2,y)}[side]
for a,b in R:
    xa,ya,wa,ha=box(a); xb,yb,wb,hb=box(b)
    if xa+wa<xb: p,q=mid(a,'r'),mid(b,'l')
    elif xb+wb<xa: p,q=mid(a,'l'),mid(b,'r')
    elif ya>yb: p,q=mid(a,'b'),mid(b,'t')
    else: p,q=mid(a,'t'),mid(b,'b')
    c.setStrokeColorRGB(.2,.2,.5); c.setLineWidth(1.2); c.line(*p,*q)
    c.circle(*q,3,fill=1)             # сторона «один»
    c.setFont('F',8); c.drawString(p[0]+4,p[1]+4,'N'); c.drawString(q[0]+4,q[1]+4,'1')
for n,(x,y,cols) in T.items():
    _,yb,_,h=box(n)
    c.setFillColorRGB(.85,.9,1); c.setStrokeColorRGB(0,0,0); c.setLineWidth(1); c.rect(x,yb,W,h,fill=1)
    c.setFillColorRGB(.2,.3,.6); c.rect(x,y-RH,W,RH,fill=1)
    c.setFillColorRGB(1,1,1); c.setFont('FB',10); c.drawString(x+6,y-RH+5,n)
    c.setFillColorRGB(0,0,0)
    for i,(col,fl) in enumerate(cols):
        yy=y-RH*(i+2)+5; c.setFont('FB' if 'PK' in fl else 'F',9); c.drawString(x+6,yy,col); c.drawRightString(x+W-6,yy,fl)
        c.setStrokeColorRGB(.6,.6,.7); c.line(x,y-RH*(i+2),x+W,y-RH*(i+2))
c.save()
