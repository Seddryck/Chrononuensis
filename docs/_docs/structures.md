---
title: Structures
tags: [quick-start]
---

Chrononuensis provides a set of **predefined structures** for parsing and representing date-based information. Each structure has:

- A **default format** used for parsing.
- A list of **components** extracted from the input.

## Generated structures and parsers

Each structure in this list has a public parser with the same name followed by `Parser`. With the exception of `MonthDay`, these structures implement [`ICalendarPeriod`]({{ '/docs/period/' | relative_url }}). `MonthDay` is parsable but does not represent a continuous time span because it does not include a year.

{% for struct in site.data.structs %}
## {{ struct.name }}

**Default Format:** `{{ struct.default }}`  

<table>
  <thead>
    <tr>
      <th>Component</th>
      <th>Type</th>
      <th>Min</th>
      <th>Max</th>
    </tr>
  </thead>
  <tbody>
{% for part in struct.parts %}
    <tr>
      <td><strong>{{ part.name }}</strong></td>
      <td><code>{{ part.type }}</code></td>
      <td>{{ part.min | default: "N/A" }}</td>
      <td>{{ part.max | default: "N/A" }}</td>
    </tr>
{% endfor %}
  </tbody>
</table>
{% endfor %}

## Hand-written period types

`CustomPeriod` implements [`ICalendarPeriod`]({{ '/docs/period/' | relative_url }}) for an arbitrary half-open range between two `DateOnly` values. It does not have a matching parser or a default format.

`InstantPeriod` represents a half-open range of instants with `DateTimeOffset` endpoints and supports sub-day precision. See [Instant periods]({{ '/docs/instant-period/' | relative_url }}) for its construction and offset policy.
