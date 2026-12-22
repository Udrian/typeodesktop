# TypeODesktop

## Input aliases in TypeDitor

With the TypeODesktop module installed, add a KeyboardInputService or
MouseInputService child to the game in the component tree. Select the service
and edit its Aliases property to add named keys or mouse buttons. Alias names
must be unique within each service.
Each service can be configured only once across a game and its base games.

The mappings are saved with the game and applied before its `InternalInitialize`
method runs. Game code can then query them with, for example,
`KeyboardInputService.IsDown("Jump")` or `MouseInputService.IsPressed("Fire")`.
Remove any hand-written `SetKeyAlias` calls for the same service and name;
registering the same alias twice throws.

Add a keyboard or mouse service child to an entity, scene, or logic to use it
in that component's Graph panel. Connect its pressed, released, or held event
to a handler or input. Held fires every frame, including the first pressed
frame. The generic connectors fire for every physical key or button, including
unmapped inputs. Use the `+` beside an event to select configured aliases and
add separate connectors for them; each connector can be wired independently.
The list includes aliases configured on the project's game services. An unknown
or removed alias matches nothing. Configure mappings on the game service, not
on the graph's service child. The editor viewer runs a separate game and does
not apply the game's alias mappings, so alias-filtered events do not match there.

## Configurable event payloads

`KeyboardInputEvent.Key` and `MouseInputEvent.Button` are editable
`TypeOProperty` enum fields. Inputs using these payload types have a diamond
connector in the Graph panel; open it to select the key or button, then Apply.
An unrelated event can trigger the input with the configured payload.
Each trigger creates a fresh payload, preserving the original sender and scope.
Without saved values, keyboard payloads use `KeyboardKey.Unknown` and mouse
payloads use `MouseButton.Left`. Existing constructors taking a physical key or
button and the services' emitted event values are unchanged.