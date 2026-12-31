Responder
=========
.. contents:: Table of Contents
   :depth: 2
   :local:

The responder middleware completes an upstream response after the Ocelot pipeline has finished processing downstream requests.
It maps pipeline errors to HTTP status codes, writes downstream responses, and applies authentication challenges to the upstream response.

Responder Middleware
--------------------

  Class: :class:`Ocelot.Responder.ResponderMiddleware`

:class:`ResponderMiddleware` calls the configured downstream pipeline, then:

* returns the downstream response when no pipeline errors exist;
* maps Ocelot errors to upstream status codes;
* writes quota-exceeded downstream responses;
* restores unauthenticated challenges;
* adds an insufficient-scope Bearer challenge for scope authorization failures.

Custom responder implementations can implement :class:`IHttpResponder`, but the default implementation is :class:`HttpContextResponder`.

Challenge Header Handling
-------------------------

Authentication middleware generates :ref:`WWW-Authenticate challenges <authentication-www-authenticate>` and stores them in ``HttpContext.Items``.
The responder middleware restores the challenge after the downstream pipeline recreates or overwrites the upstream response.

When forwarding an origin response, :class:`HttpContextResponder` preserves ``WWW-Authenticate`` values from downstream headers.
Gateway-generated challenges replace a gateway challenge set, preventing the same challenge from being appended twice.
