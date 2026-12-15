# /// script
# requires-python = ">=3.12"
# dependencies = ["diagrams==0.25.1"]
# ///
"""LOINCForge system map: the architecture diagram as code.

Render from the repo root with `uv run docs/architecture/diagram.py` (needs Graphviz). It writes
`docs/architecture/architecture.png`, which the README embeds. Update this file in the same PR as any change to a
component, service, integration, data store or piece of infrastructure (rules in docs/architecture/CLAUDE.md).
"""

import os
import shutil
import sys
from pathlib import Path

from diagrams import Cluster, Diagram, Edge
from diagrams.custom import Custom
from diagrams.generic.compute import Rack
from diagrams.generic.place import Datacenter
from diagrams.generic.storage import Storage
from diagrams.onprem.ci import GithubActions
from diagrams.onprem.client import User
from diagrams.onprem.compute import Server
from diagrams.onprem.database import PostgreSQL
from diagrams.onprem.queue import RabbitMQ
from diagrams.programming.flowchart import MultipleDocuments
from diagrams.programming.framework import DotNet, FastAPI, React
from diagrams.programming.language import Python

HERE = Path(__file__).resolve().parent
ICONS = HERE / "icons"
PLANNED = {"style": "dashed", "color": "#8B949E"}

GRAPH = {"fontsize": "22", "pad": "0.4", "nodesep": "0.55", "ranksep": "1.1", "splines": "spline"}
CLUSTER = {"fontsize": "15", "margin": "18"}


def ensure_graphviz_on_path() -> None:
    """diagrams shells out to Graphviz's `dot`; winget installs it without adding it to PATH."""
    if shutil.which("dot"):
        return
    windows_default = Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "Graphviz" / "bin"
    if (windows_default / "dot.exe").exists():
        os.environ["PATH"] = f"{windows_default}{os.pathsep}{os.environ.get('PATH', '')}"
        return
    sys.exit("Graphviz is missing: winget install Graphviz.Graphviz | apt install graphviz | brew install graphviz")


def draw() -> None:
    with Diagram(
        "LOINCForge · system map",
        filename=str(HERE / "architecture"),
        outformat="png",
        show=False,
        direction="LR",
        graph_attr=GRAPH,
    ):
        mapper = User("Mapper\n(terminologist)")
        lis = Rack("LIS / LIMS\ncatalog export")
        analyzer = Rack("Lab analyzer\nHL7 v2 · ASTM E1394\n(phase 4)")

        with Cluster("Web · React + TypeScript", graph_attr=CLUSTER):
            web = React("Review app\nqueue · LOINC search")

        with Cluster("Core · .NET 10 · DDD + CQRS", graph_attr=CLUSTER):
            api = DotNet("API\nauth · tenants (RLS)\noutbox")
            catalog = DotNet("Catalog import\nStrategy readers")
            mapping = DotNet("Mapping & review\nSpecification policy")
            fhir = DotNet("FHIR export\nConceptMap · $translate")

        with Cluster("AI service · Python 3.12 (internal only)", graph_attr=CLUSTER):
            suggest = FastAPI("/suggest")
            pipeline = Python("Mapping pipeline\nnormalize → retrieve\n→ re-rank → calibrate")
            training = Python("Training + evals\nfine-tune · top-1 / top-5")
            loader = Python("LOINC loader job")

        with Cluster("Data", graph_attr=CLUSTER):
            database = PostgreSQL("PostgreSQL 18 + pgvector\ncore · ai · terminology")
            queue = RabbitMQ("RabbitMQ\nmapping jobs")
            files = Storage("File storage\nuploaded catalogs")

        with Cluster("Standards", graph_attr=CLUSTER):
            loinc = MultipleDocuments("LOINC® release\nlocal licensed copy")
            hapi = Server("HAPI FHIR server\nvalidation (dev)")

        with Cluster("Platform", graph_attr=CLUSTER):
            keycloak = Custom("Keycloak\nOIDC", str(ICONS / "keycloak.png"))
            telemetry = Custom("OpenTelemetry\ntraces · metrics", str(ICONS / "opentelemetry.png"))
            ci = GithubActions("GitHub Actions\nCI · eval gate")
            cloud = Datacenter("Cloud target\nto be decided (ADR)")

        # Main flows only: the map shows every component and its icon; the flows live in the README and ADRs.
        # The Platform cluster is a legend of shared tools, so its nodes carry no edges.
        mapper >> web >> Edge(label="HTTPS + JWT") >> api
        lis >> Edge(label="CSV · XLSX") >> api
        analyzer >> Edge(label="messages", **PLANNED) >> api
        api >> [catalog, mapping, fhir]
        api >> database
        catalog >> files
        api >> Edge(label="mapping jobs") >> queue
        queue >> Edge(label="jobs ⇄ suggestions", dir="both") >> pipeline
        api >> Edge(label="internal token") >> suggest >> pipeline
        training >> Edge(label="models") >> pipeline
        pipeline >> database
        loinc >> loader >> database
        fhir >> Edge(label="validate") >> hapi
        _ = (keycloak, telemetry, ci, cloud)


if __name__ == "__main__":
    ensure_graphviz_on_path()
    draw()
