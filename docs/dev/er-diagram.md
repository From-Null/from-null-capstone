# ER Diagram

```mermaid
erDiagram
    CellType {
        string displayName
        string description
        bool hasNucleus
        GameObject model
        Vector3 modelRotation
        Texture2D thumbnail
        string[] transparentObjects
    }
    Kingdom {
        string scientificName
        string commonName
        string description
        string infoUri
    }
    ModelOrganellePart {
        string objectName
    }
    Organelle {
        string displayName
        string description
    }
    Species {
        string commonName
        string genusName
        string speciesName
        string description
        string infoUri
        bool isMulticellular
    }
    CellType }o--|| Species : species
    CellType ||--o{ ModelOrganellePart : parts
    ModelOrganellePart }o--|| Organelle : organelle
    Species }o--|| Kingdom : kingdom
```
