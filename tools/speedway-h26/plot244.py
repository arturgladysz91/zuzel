"""Plot measured M6 samples. Requires matplotlib."""
import gzip
import json
from pathlib import Path
import sys
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

root = Path(sys.argv[1])
def read(name):
    with gzip.open(root / f"run-screen-{name}.json.gz") as f:
        return json.load(f)

colors = ["#ae4a20", "#006e77"]
plt.rcParams.update({"axes.spines.top": False, "axes.spines.right": False,
                     "axes.edgecolor": "#a1afbe", "text.color": "#1a3148",
                     "axes.labelcolor": "#1a3148", "font.size": 11,
                     "xtick.color": "#314a62", "ytick.color": "#314a62"})

def chart(name, title, labels):
    fig, axes = plt.subplots(len(labels), 1, figsize=(10, 2*len(labels)+1.15), sharex=True)
    fig.subplots_adjust(left=.11, right=.97, top=1-.8/fig.get_figheight(),
                        bottom=.65/fig.get_figheight(), hspace=.23)
    fig.text(.05, 1-.34/fig.get_figheight(), title, fontsize=15, weight="bold")
    for ax, label in zip(axes, labels):
        ax.grid(axis="y", alpha=.28)
        ax.set_ylabel(label)
    return fig, axes

def save(fig, ax, name, xlabel):
    ax[-1].set_xlabel(xlabel)
    fig.legend(*ax[0].get_legend_handles_labels(), loc="upper right", ncol=2, frameon=False)
    fig.savefig(root / (name+".png"), dpi=135)
    plt.close(fig)

series = [read(i)["points"] for i in ("A-base","B2e-base")]
for name, title, fields in [
    ("launch", "Motoarena    /    Start i rozpędzanie", [("Kph","km/h"),("Along","m/s²")]),
    ("traction", "Motoarena    /    Praca napędu", [("Drive","Drive"), ("Rpm","obr./min"),
                                                ("RearSlip","Poślizg tyłu"),("FrontNormal","Przód [N]")])]:
    fig, axes = chart(name, title, [v for k,v in fields])
    for ax, (field, _) in zip(axes, fields):
        for points, color, label in zip(series, colors, ["H62-A","B2e"]):
            part = [x for x in points if x["Time"]<=6]
            ax.plot([x["Time"] for x in part],[x[field] for x in part], color=color, label=label, lw=1.6)
        ax.set_xlim(0,6)
        if field=="RearSlip":
            ax.set_yscale("symlog",linthresh=.4)
            ax.set_yticks([0,.4,1,4,12],["0","0,4","1","4","12"])
    save(fig, axes, name, "Czas od startu [s]")

fig, axes = chart("entry","Od wyjścia do drugiego łuku    /    Cel 100 km/h",["km/h","Drive"])
for id_,color,label in zip(["A-100","B2e-100"],colors,["H62-A","B2e"]):
    data = read(id_)
    entry = data["report"]["windows"][1]["w"]["Entry"]
    for ax,field in zip(axes,["Kph","Drive"]):
        part = [x for x in data["points"] if -62<=x["Station"]-entry<=15]
        ax.plot([x["Station"]-entry for x in part],[x[field] for x in part],color=color,label=label,lw=1.6)
        ax.set_xlim(-62,15)
for ax in axes:
    ax.axvspan(0,15,color="#e1ebf3",zorder=-1)
    ax.axvline(0,color="#536d85",ls="--",lw=1)
    ax.axvline(-35.55,color=colors[1],ls=":",lw=1)
axes[0].text(1,89,"Łuk",fontsize=10)
axes[0].text(-34,69,"Redukcja B2e",fontsize=10,color=colors[1])
save(fig,axes,"entry","Stacja względem geometrycznego wejścia [m]")
