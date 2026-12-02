import openpyxl, re
from openpyxl.chart import LineChart, Reference
SRC="/tmp/claude-0/work/БУ/Задание 7/dataset_2026.xlsx"
CAT={"пылесосы":"Пылесосы","телевизоры":"Телевизоры","холодильники":"Холодильники","стиральные машины":"Стиральные машины","мелкая бытовая техника":"Мелкая бытовая техника"}
PROD={"утюг philips":"Утюг Philips","пылесос dyson":"Пылесос Dyson","пылесос dison":"Пылесос Dyson","чайник kitfort":"Чайник Kitfort","холодильник lg":"Холодильник LG",
 "телевизор samsung":"Телевизор Samsung","телевизор samsung 4k":"Телевизор Samsung","стиральная машина bosch":"Стиральная машина Bosch","микроволновая печь midea":"Микроволновая печь Midea"}
MGR={"иванов и.и.":"Иванов И.И.","смирнова е.в.":"Смирнова Е.В.","сидоров в.к.":"Сидоров В.К.","петрова а.с.":"Петрова А.С."}
LAT=str.maketrans("aeopcxy","аеорсху")   # латиница, замаскированная под кириллицу, в обратную сторону не нужна; см. ниже
def norm(s): return re.sub(r"\s+"," ",str(s)).strip().lower()
def fix_cyr(s): return s.replace("a","а").replace("c","с") if re.search("[а-я]",s) else s   # «мелкaя бытовaя техникa»
wb=openpyxl.load_workbook(SRC); ws=wb.active
out=openpyxl.Workbook(); o=out.active; o.title="clean"
o.append(["transaction_id","date","product","category","quantity","price","shop","manager","revenue"])
seen=set(); n=0
for r in ws.iter_rows(min_row=2,values_only=True):
    tid=re.sub(r"^TXN-?","TXN-",str(r[0]).strip())
    if tid in seen: continue
    seen.add(tid); n+=1
    q=int(re.sub(r"\D","",str(r[4]))); p=int(re.sub(r"\D","",str(r[5])))
    cat=CAT.get(fix_cyr(norm(r[3])),"Не указана") if r[3] else "Не указана"
    o.append([tid,r[1].date(),PROD[norm(r[2])],cat,q,p,str(r[6]).strip(),MGR[norm(r[7])],f"=E{n+1}*F{n+1}"])
for row in o.iter_rows(min_row=2,min_col=2,max_col=2):
    row[0].number_format="DD.MM.YYYY"
m=out.create_sheet("monthly"); m.append(["month","revenue"])
names=["Январь","Февраль","Март","Апрель","Май","Июнь","Июль","Август","Сентябрь","Октябрь","Ноябрь","Декабрь"]
for i,nm in enumerate(names,1):
    m.append([nm,f"=SUMPRODUCT((MONTH(clean!$B$2:$B${n+1})={i})*clean!$I$2:$I${n+1})",f"=AVERAGE($B$2:$B$13)"])
m["C1"]="average"
ch=LineChart(); ch.title="Выручка по месяцам, 2026"; ch.x_axis.title="Месяц"; ch.y_axis.title="Выручка"
ch.add_data(Reference(m,min_col=2,max_col=3,min_row=1,max_row=13),titles_from_data=True); ch.set_categories(Reference(m,min_col=1,min_row=2,max_row=13))
ch.width=26; ch.height=12; m.add_chart(ch,"E2")
out.save("module7/clean_dataset_2026.xlsx"); print(n,"rows")
